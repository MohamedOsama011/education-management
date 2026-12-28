namespace EducationManagement.Modules.TenantWorkspace.Contracts;

/// <summary>Safe public view of a Tenant.</summary>
public sealed record TenantSummary(
    Guid Id,
    Guid OwnerUserId,
    string Name,
    string TimeZoneId,
    int DefaultLateGraceMinutes,
    string AccessState);

/// <summary>Read contract for Tenants by server-resolved id only (never a client-supplied selector).</summary>
public interface ITenantDirectory
{
    Task<TenantSummary?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
