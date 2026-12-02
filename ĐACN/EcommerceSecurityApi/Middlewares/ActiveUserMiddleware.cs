using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using EcommerceSecurityApi.Data;
using EcommerceSecurityApi.Helpers;
using EcommerceSecurityApi.Services;
using Microsoft.EntityFrameworkCore;

namespace EcommerceSecurityApi.Middlewares;

public class ActiveUserMiddleware
{
    private readonly RequestDelegate _next;

    public ActiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        AppDbContext dbContext,
        ITokenBlacklistService blacklistService,
        ISecurityDefenseConfig defenseConfig,
        ISecurityLogService securityLogService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var clientIp = ClientInfoHelper.GetClientIpAddress(context);
            var targetResource = $"{context.Request.Method} {context.Request.Path.Value}";
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int? parsedUserId = int.TryParse(userIdClaim, out int uid) ? uid : null;
            var username = context.User.Identity?.Name ?? (parsedUserId.HasValue ? $"User_{parsedUserId}" : "Anonymous");

            // 1. Kiểm tra Token Blacklist (OWASP API2: Chống sử dụng lại Token đã Đăng xuất / Revoke)
            var jti = context.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value
                      ?? context.User.FindFirst("jti")?.Value;

            if (defenseConfig.EnableTokenRevocation && !string.IsNullOrEmpty(jti) && blacklistService.IsTokenRevoked(jti))
            {
                await securityLogService.LogIncidentAsync(
                    incidentType: "TOKEN_REVOKED_REUSE",
                    severity: "Warning",
                    description: $"Phát hiện tái sử dụng JWT Token đã đăng xuất (JTI: {jti}) của tài khoản '{username}'. Yêu cầu bị chặn bởi ActiveUserMiddleware.",
                    targetResource: targetResource,
                    userId: parsedUserId,
                    username: username,
                    ipAddress: clientIp
                );

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";

                var revokedObj = new
                {
                    success = false,
                    statusCode = StatusCodes.Status401Unauthorized,
                    error = "TOKEN_REVOKED",
                    message = "🛡️ [PHIÊN ĐĂNG NHẬP ĐÃ HẾT HIỆU LỰC]: Mã JWT Token này đã bị thu hồi do người dùng đã đăng xuất khỏi hệ thống. Vui lòng đăng nhập lại!",
                    timestamp = DateTime.UtcNow
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(revokedObj));
                return;
            }

            // 2. Kiểm tra cờ IsActive của tài khoản trong Database (nếu bật EnableActiveUserCheck)
            if (defenseConfig.EnableActiveUserCheck && parsedUserId.HasValue)
            {
                int userId = parsedUserId.Value;
                var isActive = await dbContext.Users
                    .Where(u => u.Id == userId)
                    .Select(u => (bool?)u.IsActive)
                    .FirstOrDefaultAsync();

                if (!isActive.HasValue)
                {
                    await securityLogService.LogIncidentAsync(
                        incidentType: "DELETED_ACCOUNT_ACCESS",
                        severity: "Critical",
                        description: $"Tài khoản đã bị xóa '{username}' (ID: {userId}) cố gắng sử dụng Token cũ để gọi '{targetResource}'.",
                        targetResource: targetResource,
                        userId: userId,
                        username: username,
                        ipAddress: clientIp
                    );

                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";

                    var deletedObj = new
                    {
                        success = false,
                        statusCode = StatusCodes.Status401Unauthorized,
                        error = "ACCOUNT_DELETED",
                        message = "🛡️ [TÀI KHOẢN KHÔNG TỒN TẠI]: Tài khoản này đã bị Quản trị viên xóa khỏi hệ thống!",
                        timestamp = DateTime.UtcNow
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(deletedObj));
                    return;
                }

                if (!isActive.Value)
                {
                    await securityLogService.LogIncidentAsync(
                        incidentType: "SUSPENDED_ACCOUNT_ACCESS",
                        severity: "Critical",
                        description: $"Tài khoản đang bị khóa '{username}' (ID: {userId}) cố gắng truy cập '{targetResource}' bằng Token còn hạn.",
                        targetResource: targetResource,
                        userId: userId,
                        username: username,
                        ipAddress: clientIp
                    );

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";

                    var responseObj = new
                    {
                        success = false,
                        statusCode = StatusCodes.Status403Forbidden,
                        error = "ACCOUNT_SUSPENDED",
                        message = "🛡️ [TÀI KHOẢN BỊ KHÓA]: Tài khoản của bạn đã bị Quản trị viên vô hiệu hóa do phát hiện hành vi vi phạm an toàn thông tin!",
                        timestamp = DateTime.UtcNow
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(responseObj));
                    return;
                }
            }
        }

        await _next(context);
    }
}
