using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Application;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure;

/// <summary>Active-membership lookups against <c>tenant_memberships</c>.</summary>
public sealed class MembershipDirectory(IdentityAccessDbContext context) : IMembershipDirectory
{
    public async Task<MembershipSummary?> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var membership = await context.Set<TenantMembership>().AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.UserId == userId && candidate.Status == MembershipStatuses.Active,
                cancellationToken).ConfigureAwait(false);
        return membership is null ? null : MembershipProvisioner.ToSummary(membership);
    }

    public async Task<MembershipSummary?> GetByIdAsync(Guid membershipId, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var membership = await context.Set<TenantMembership>().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == membershipId, cancellationToken).ConfigureAwait(false);
        return membership is null ? null : MembershipProvisioner.ToSummary(membership);
    }
}
