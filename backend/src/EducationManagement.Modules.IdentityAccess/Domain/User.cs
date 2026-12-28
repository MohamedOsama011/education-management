namespace EducationManagement.Modules.IdentityAccess.Domain;

/// <summary>
/// Authentication identity mapped to the approved <c>users</c> table. Password material is the
/// ASP.NET Core Identity hash in <see cref="PasswordHash"/>; it is never exposed through contracts.
/// </summary>
public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string? Email { get; set; }

    public string? NormalizedEmail { get; set; }

    public string? Phone { get; set; }

    public string? NormalizedPhone { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public bool TwoFactorEnabled { get; set; }

    public DateTimeOffset? LastLoginAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];

    public ICollection<TenantMembership> Memberships { get; set; } = [];
}
