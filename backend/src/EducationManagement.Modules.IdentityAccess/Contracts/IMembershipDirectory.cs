namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>Safe public view of a TenantMembership.</summary>
public sealed record MembershipSummary(
    Guid Id,
    Guid TenantId,
    Guid UserId,
    string MembershipType,
    string Status,
    DateTimeOffset JoinedAtUtc);

/// <summary>Read contract for memberships; Tenant context is resolved only from these rows.</summary>
public interface IMembershipDirectory
{
    /// <summary>Gets the User's single active membership, or <see langword="null"/> when none exists.</summary>
    Task<MembershipSummary?> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<MembershipSummary?> GetByIdAsync(Guid membershipId, CancellationToken cancellationToken = default);
}

/// <summary>Outcome of a membership revocation, for same-transaction audit attribution.</summary>
public sealed record MembershipRevocationResult(
    Guid UserId,
    Guid MembershipId,
    Guid TenantId,
    int RevokedTokenCount);

/// <summary>Write contract for provisioning memberships.</summary>
public interface IMembershipProvisioner
{
    /// <summary>Creates the active <c>Owner</c> membership for a newly provisioned Tenant.</summary>
    Task<MembershipSummary> CreateOwnerMembershipAsync(
        Guid tenantId,
        Guid userId,
        Guid membershipId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes a membership and, in the same transaction, revokes the User's refresh tokens with
    /// reason <c>MembershipRevoked</c> (internal hook; no HTTP surface in this slice). Returns the
    /// revocation facts the caller records as an <c>AuthRefreshTokenRevoked</c> audit entry in the
    /// same transaction (FR-028).
    /// </summary>
    Task<MembershipRevocationResult> RevokeMembershipAsync(Guid membershipId, DateTimeOffset now, CancellationToken cancellationToken = default);
}
