using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Security;

/// <summary>
/// Validated authentication and security configuration. Secret values are held only in memory
/// and are never written to logs or error messages.
/// </summary>
public sealed class AuthSecurityOptions
{
    public const string SectionName = "Auth";

    public const string CorsSectionName = "Cors";

    public JwtOptions Jwt { get; init; } = new();

    public RefreshTokenOptions RefreshToken { get; init; } = new();

    public CookieOptionsSettings Cookies { get; init; } = new();

    public AntiforgerySettings Antiforgery { get; init; } = new();

    public PasswordPolicySettings Password { get; init; } = new();

    public PublicRegistrationSettings PublicRegistration { get; init; } = new();

    public IReadOnlyList<string> CorsAllowedOrigins { get; init; } = [];

    public int CorsPreflightMaxAgeSeconds { get; init; } = 600;

    public RateLimitSettings RateLimiting { get; init; } = new();
}

/// <summary>JWT access-token settings.</summary>
public sealed class JwtOptions
{
    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SigningKey { get; init; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; init; } = 15;
}

/// <summary>Refresh-token lifetime settings.</summary>
public sealed class RefreshTokenOptions
{
    public int LifetimeDays { get; init; } = 7;
}

/// <summary>Refresh and antiforgery cookie settings shared by auth flows.</summary>
public sealed class CookieOptionsSettings
{
    public string RefreshCookieName { get; init; } = "em_refresh";

    public string AntiforgeryCookieName { get; init; } = "em_csrf";

    public bool Secure { get; init; }

    public SameSiteMode SameSite { get; init; } = SameSiteMode.Strict;

    public string Path { get; init; } = "/api/v1/auth";

    public string? Domain { get; init; }
}

/// <summary>Antiforgery request-token header settings.</summary>
public sealed class AntiforgerySettings
{
    public string HeaderName { get; init; } = "X-CSRF-TOKEN";
}

/// <summary>Identity password policy bounds.</summary>
public sealed class PasswordPolicySettings
{
    public int MinimumLength { get; init; } = 12;

    public int MaximumLength { get; init; } = 128;

    public bool RequireUppercase { get; init; } = true;

    public bool RequireLowercase { get; init; } = true;

    public bool RequireDigit { get; init; } = true;

    public bool RequireNonAlphanumeric { get; init; } = true;
}

/// <summary>Public-registration launch-gate setting. Disabled by default.</summary>
public sealed class PublicRegistrationSettings
{
    public bool Enabled { get; init; }
}

/// <summary>Named auth rate-limit policy configuration.</summary>
public sealed class RateLimitPolicySettings
{
    public int PermitLimit { get; init; }

    public int WindowMinutes { get; init; }

    public TimeSpan Window => TimeSpan.FromMinutes(WindowMinutes);
}

/// <summary>Configurable named auth rate-limit policies.</summary>
public sealed class RateLimitSettings
{
    public RateLimitPolicySettings Register { get; init; } = new() { PermitLimit = 5, WindowMinutes = 10 };

    public RateLimitPolicySettings Login { get; init; } = new() { PermitLimit = 10, WindowMinutes = 5 };

    public RateLimitPolicySettings AuthCookie { get; init; } = new() { PermitLimit = 30, WindowMinutes = 5 };

    public RateLimitPolicySettings AuthSensitive { get; init; } = new() { PermitLimit = 30, WindowMinutes = 5 };

    public RateLimitPolicySettings Csrf { get; init; } = new() { PermitLimit = 30, WindowMinutes = 5 };
}
