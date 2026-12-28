using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Security;

/// <summary>
/// Server-resolved Tenant context for one authenticated request. Built only from the
/// authenticated User's single active membership; a client-supplied TenantId is never consulted.
/// </summary>
public sealed record TenantContext(
    UserSummary User,
    MembershipSummary Membership,
    TenantSummary Tenant)
{
    public const string ItemKey = "TenantContext";

    public Guid UserId => User.Id;

    public Guid MembershipId => Membership.Id;

    public Guid TenantId => Tenant.Id;

    public static TenantContext? From(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return httpContext.Items.TryGetValue(ItemKey, out var value) ? value as TenantContext : null;
    }

    public static TenantContext Require(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return From(httpContext)
            ?? throw new global::EducationManagement.BuildingBlocks.Errors.AuthProblemException(
                global::EducationManagement.BuildingBlocks.Errors.AuthErrorCodes.TenantAccessDenied);
    }
}
