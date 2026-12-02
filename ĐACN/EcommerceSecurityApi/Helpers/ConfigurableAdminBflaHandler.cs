using EcommerceSecurityApi.Services;
using Microsoft.AspNetCore.Authorization;

namespace EcommerceSecurityApi.Helpers;

public class ConfigurableAdminBflaRequirement : IAuthorizationRequirement { }

/// <summary>
/// Authorization Handler phục vụ kiểm chứng BFLA (OWASP API5:2023) ở cả 2 chế độ Trước (Tắt BFLA) và Sau (Bật BFLA).
/// </summary>
public class ConfigurableAdminBflaHandler : AuthorizationHandler<ConfigurableAdminBflaRequirement>
{
    private readonly ISecurityDefenseConfig _defenseConfig;

    public ConfigurableAdminBflaHandler(ISecurityDefenseConfig defenseConfig)
    {
        _defenseConfig = defenseConfig;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ConfigurableAdminBflaRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        // Chế độ Lab BEFORE (Đã tắt phòng thủ BFLA): Mọi tài khoản đã đăng nhập đều lọt qua
        if (!_defenseConfig.EnableBflaDefense)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Chế độ AFTER (Mặc định An toàn): Bắt buộc phải có vai trò Admin
        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
