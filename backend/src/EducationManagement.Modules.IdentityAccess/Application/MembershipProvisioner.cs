using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>Creates the active <c>Owner</c> membership during signup (same transaction as caller).</summary>
public sealed class MembershipProvisioner(IdentityAccessDbContext context) : IMembershipProvisioner
{
    public async Task<MembershipSummary> CreateOwnerMembershipAsync(
        Guid tenantId,
        Guid userId,
        Guid membershipId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var membership = new TenantMembership
        {
            Id = membershipId,
            TenantId = tenantId,
            UserId = userId,
            MembershipType = MembershipTypes.Owner,
            Status = MembershipStatuses.Active,
            JoinedAtUtc = now,
            RevokedAtUtc = null,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        context.Set<TenantMembership>().Add(membership);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ToSummary(membership);
    }

    public async Task<MembershipRevocationResult> RevokeMembershipAsync(Guid membershipId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var membership = await context.Set<TenantMembership>()
            .FirstOrDefaultAsync(candidate => candidate.Id == membershipId, cancellationToken).ConfigureAwait(false);
        if (membership is null)
        {
            return new MembershipRevocationResult(Guid.Empty, membershipId, Guid.Empty, 0);
        }

        if (membership.Status == MembershipStatuses.Revoked)
        {
            return new MembershipRevocationResult(membership.UserId, membership.Id, membership.TenantId, 0);
        }

        membership.Status = MembershipStatuses.Revoked;
        membership.RevokedAtUtc = now;
        membership.UpdatedAtUtc = now;

        var activeTokens = await context.Set<RefreshToken>()
            .Where(token => token.UserId == membership.UserId && token.RevokedAtUtc == null && token.ReplacedByTokenId == null)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = RefreshTokenRevocationReasons.MembershipRevoked;
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new MembershipRevocationResult(membership.UserId, membership.Id, membership.TenantId, activeTokens.Count);
    }

    internal static MembershipSummary ToSummary(TenantMembership membership) =>
        new(membership.Id, membership.TenantId, membership.UserId, membership.MembershipType, membership.Status, membership.JoinedAtUtc);
}
