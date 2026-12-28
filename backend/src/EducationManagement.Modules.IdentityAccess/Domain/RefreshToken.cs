namespace EducationManagement.Modules.IdentityAccess.Domain;

/// <summary>Approved refresh-token revocation reasons (no other value may be stored).</summary>
public static class RefreshTokenRevocationReasons
{
    public const string Logout = "Logout";

    public const string PasswordChanged = "PasswordChanged";

    public const string ReuseDetected = "ReuseDetected";

    public const string MembershipRevoked = "MembershipRevoked";

    public const string AdminRevoked = "AdminRevoked";

    public static IReadOnlySet<string> All { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        Logout,
        PasswordChanged,
        ReuseDetected,
        MembershipRevoked,
        AdminRevoked,
    };
}

/// <summary>
/// Hashed rotating refresh credential mapped to <c>refresh_tokens</c>. Only the SHA-256 hash of
/// the raw token is stored; the raw value exists only for cookie transport.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;

    public Guid FamilyId { get; set; }

    public DateTimeOffset IssuedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public Guid? ReplacedByTokenId { get; set; }

    public RefreshToken? ReplacedByToken { get; set; }

    public string? RevokedReason { get; set; }

    public System.Net.IPAddress? CreatedByIp { get; set; }

    public string? UserAgent { get; set; }

    /// <summary>Gets whether the token may still be presented for rotation.</summary>
    public bool IsUsable(DateTimeOffset now) =>
        RevokedAtUtc is null && ReplacedByTokenId is null && ExpiresAtUtc > now;

    /// <summary>Gets whether the token was already rotated away (presentation is reuse).</summary>
    public bool IsReplaced => ReplacedByTokenId is not null;
}
