using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.TenantWorkspace.Application;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Domain;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.TenantWorkspace.Infrastructure;

/// <summary>Authoritative Tenant access-state reads for server-side context resolution.</summary>
public sealed class TenantDirectory(TenantWorkspaceDbContext context) : ITenantDirectory
{
    public async Task<TenantSummary?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var tenant = await context.Set<Tenant>().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == tenantId, cancellationToken).ConfigureAwait(false);
        return tenant is null ? null : TenantProvisioner.ToSummary(tenant);
    }
}
