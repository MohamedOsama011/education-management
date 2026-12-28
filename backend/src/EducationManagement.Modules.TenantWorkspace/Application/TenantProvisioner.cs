using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Domain;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.TenantWorkspace.Application;

/// <summary>Creates Tenants during orchestrated signup (same transaction as caller).</summary>
public sealed class TenantProvisioner(TenantWorkspaceDbContext context) : ITenantProvisioner
{
    public async Task<TenantSummary> CreateTenantAsync(CreateTenantCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var tenant = new Tenant
        {
            Id = command.TenantId,
            OwnerUserId = command.OwnerUserId,
            Name = command.Name.Trim(),
            TimeZoneId = "Africa/Cairo",
            DefaultLateGraceMinutes = 0,
            AccessState = TenantAccessStates.Full,
            AccessStateChangedAtUtc = command.Now,
            CreatedAtUtc = command.Now,
            UpdatedAtUtc = command.Now,
        };
        context.Set<Tenant>().Add(tenant);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ToSummary(tenant);
    }

    internal static TenantSummary ToSummary(Tenant tenant) =>
        new(tenant.Id, tenant.OwnerUserId, tenant.Name, tenant.TimeZoneId, tenant.DefaultLateGraceMinutes, tenant.AccessState);
}
