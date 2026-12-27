using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Domain;

namespace EducationManagement.API.Security;

/// <summary>
/// Resolves Tenant context from authoritative membership/Tenant contracts on every request
/// (no authorization cache). Returns <see langword="null"/> for inactive Users, missing/revoked
/// memberships, or Suspended/missing Tenants.
/// </summary>
public sealed class TenantContextResolver(
    IUserDirectory userDirectory,
    IMembershipDirectory membershipDirectory,
    ITenantDirectory tenantDirectory)
{
    public async Task<TenantContext?> ResolveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userDirectory.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        var membership = await membershipDirectory.GetActiveByUserIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (membership is null)
        {
            return null;
        }

        var tenant = await tenantDirectory.GetByIdAsync(membership.TenantId, cancellationToken).ConfigureAwait(false);
        if (tenant is null || string.Equals(tenant.AccessState, TenantAccessStates.Suspended, StringComparison.Ordinal))
        {
            return null;
        }

        return new TenantContext(user, membership, tenant);
    }
}
