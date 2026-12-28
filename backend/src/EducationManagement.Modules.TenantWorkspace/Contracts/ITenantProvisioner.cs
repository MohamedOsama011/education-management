namespace EducationManagement.Modules.TenantWorkspace.Contracts;

/// <summary>Command to provision a Tenant during signup.</summary>
public sealed record CreateTenantCommand(Guid TenantId, Guid OwnerUserId, string Name, DateTimeOffset Now);

/// <summary>Write contract for provisioning Tenants during orchestrated signup.</summary>
public interface ITenantProvisioner
{
    /// <summary>
    /// Creates the Tenant with <c>owner_user_id</c>, <c>Africa/Cairo</c>, grace <c>0</c>, and
    /// access state <c>Full</c>. The caller owns the surrounding transaction.
    /// </summary>
    Task<TenantSummary> CreateTenantAsync(CreateTenantCommand command, CancellationToken cancellationToken = default);
}
