namespace EcommerceSecurityApi.Services;

public class SecurityDefenseSnapshot
{
    public bool EnableBolaDefense { get; set; } = true;
    public bool EnableTokenRevocation { get; set; } = true;
    public bool EnableActiveUserCheck { get; set; } = true;
    public bool EnableRateLimiting { get; set; } = true;
    public bool EnablePriceIntegrity { get; set; } = true;
    public bool EnableBflaDefense { get; set; } = true;
    public bool EnableSecurityHeaders { get; set; } = true;
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}

public class SecurityDefenseUpdateDto
{
    public bool? EnableBolaDefense { get; set; }
    public bool? EnableTokenRevocation { get; set; }
    public bool? EnableActiveUserCheck { get; set; }
    public bool? EnableRateLimiting { get; set; }
    public bool? EnablePriceIntegrity { get; set; }
    public bool? EnableBflaDefense { get; set; }
    public bool? EnableSecurityHeaders { get; set; }
}

public interface ISecurityDefenseConfig
{
    bool EnableBolaDefense { get; set; }
    bool EnableTokenRevocation { get; set; }
    bool EnableActiveUserCheck { get; set; }
    bool EnableRateLimiting { get; set; }
    bool EnablePriceIntegrity { get; set; }
    bool EnableBflaDefense { get; set; }
    bool EnableSecurityHeaders { get; set; }
    SecurityDefenseSnapshot GetSnapshot();
    void ApplyUpdate(SecurityDefenseUpdateDto dto);
    void SetAll(bool enabled);
}

/// <summary>
/// Quản lý trạng thái bật/tắt từng lớp phòng thủ phục vụ thực nghiệm đối chứng Trước/Sau (Before/After Lab).
/// Mặc định toàn bộ cơ chế phòng thủ đều BẬT (true - Secure by Default).
/// </summary>
public class SecurityDefenseConfig : ISecurityDefenseConfig
{
    private readonly object _lock = new();

    public bool EnableBolaDefense { get; set; } = true;
    public bool EnableTokenRevocation { get; set; } = true;
    public bool EnableActiveUserCheck { get; set; } = true;
    public bool EnableRateLimiting { get; set; } = true;
    public bool EnablePriceIntegrity { get; set; } = true;
    public bool EnableBflaDefense { get; set; } = true;
    public bool EnableSecurityHeaders { get; set; } = true;
    public DateTime LastUpdatedAt { get; private set; } = DateTime.UtcNow;

    public SecurityDefenseSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return new SecurityDefenseSnapshot
            {
                EnableBolaDefense = EnableBolaDefense,
                EnableTokenRevocation = EnableTokenRevocation,
                EnableActiveUserCheck = EnableActiveUserCheck,
                EnableRateLimiting = EnableRateLimiting,
                EnablePriceIntegrity = EnablePriceIntegrity,
                EnableBflaDefense = EnableBflaDefense,
                EnableSecurityHeaders = EnableSecurityHeaders,
                LastUpdatedAt = LastUpdatedAt
            };
        }
    }

    public void ApplyUpdate(SecurityDefenseUpdateDto dto)
    {
        lock (_lock)
        {
            if (dto.EnableBolaDefense.HasValue) EnableBolaDefense = dto.EnableBolaDefense.Value;
            if (dto.EnableTokenRevocation.HasValue) EnableTokenRevocation = dto.EnableTokenRevocation.Value;
            if (dto.EnableActiveUserCheck.HasValue) EnableActiveUserCheck = dto.EnableActiveUserCheck.Value;
            if (dto.EnableRateLimiting.HasValue) EnableRateLimiting = dto.EnableRateLimiting.Value;
            if (dto.EnablePriceIntegrity.HasValue) EnablePriceIntegrity = dto.EnablePriceIntegrity.Value;
            if (dto.EnableBflaDefense.HasValue) EnableBflaDefense = dto.EnableBflaDefense.Value;
            if (dto.EnableSecurityHeaders.HasValue) EnableSecurityHeaders = dto.EnableSecurityHeaders.Value;
            LastUpdatedAt = DateTime.UtcNow;
        }
    }

    public void SetAll(bool enabled)
    {
        lock (_lock)
        {
            EnableBolaDefense = enabled;
            EnableTokenRevocation = enabled;
            EnableActiveUserCheck = enabled;
            EnableRateLimiting = enabled;
            EnablePriceIntegrity = enabled;
            EnableBflaDefense = enabled;
            EnableSecurityHeaders = enabled;
            LastUpdatedAt = DateTime.UtcNow;
        }
    }
}
