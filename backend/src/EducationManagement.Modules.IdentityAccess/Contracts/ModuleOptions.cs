namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>
/// Deployment-configurable password policy bounds (binds <c>Auth:Password</c>). Mirrors the
/// startup-validated API settings; startup fails fast when they are invalid.
/// </summary>
public sealed class IdentityPasswordOptions
{
    public const string SectionName = "Auth:Password";

    public int MinimumLength { get; set; } = 12;

    public int MaximumLength { get; set; } = 128;

    public bool RequireUppercase { get; set; } = true;

    public bool RequireLowercase { get; set; } = true;

    public bool RequireDigit { get; set; } = true;

    public bool RequireNonAlphanumeric { get; set; } = true;
}

/// <summary>JWT access-token settings (binds <c>Auth:Jwt</c>); the signing key is never logged.</summary>
public sealed class JwtAccessTokenOptions
{
    public const string SectionName = "Auth:Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; set; } = 15;
}

/// <summary>Refresh-token lifetime settings (binds <c>Auth:RefreshToken</c>).</summary>
public sealed class RefreshTokenOptionsSettings
{
    public const string SectionName = "Auth:RefreshToken";

    public int LifetimeDays { get; set; } = 7;
}
