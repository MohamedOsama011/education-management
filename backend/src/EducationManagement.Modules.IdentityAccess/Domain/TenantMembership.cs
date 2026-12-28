namespace EducationManagement.Modules.IdentityAccess.Domain;

/// <summary>Approved membership type values.</summary>
public static class MembershipTypes
{
    public const string Owner = "Owner";

    public const string Assistant = "Assistant";
}

/// <summary>Approved membership status values.</summary>
public static class MembershipStatuses
{
    public const string Active = "Active";

    public const string Revoked = "Revoked";
}

/// <summary>
/// A User's membership in exactly one Tenant, mapped to <c>tenant_memberships</c>. At most one
/// membership per User may be <c>Active</c> (partial unique index).
/// </summary>
public sealed class TenantMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public string MembershipType { get; set; } = MembershipTypes.Owner;

    public string Status { get; set; } = MembershipStatuses.Active;

    public DateTimeOffset JoinedAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}
