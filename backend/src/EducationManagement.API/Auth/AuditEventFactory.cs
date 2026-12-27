using EducationManagement.BuildingBlocks.Observability;
using EducationManagement.Modules.PlatformOperations.Contracts;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary>Builds audit write requests with the request-scoped correlation UUID bridge.</summary>
public static class AuditEventFactory
{
    public static AuditWriteRequest Create(
        HttpContext httpContext,
        DateTimeOffset now,
        Guid? tenantId,
        Guid? actorUserId,
        Guid? actorMembershipId,
        string action,
        string entityType,
        Guid? entityId,
        string? beforeJson = null,
        string? afterJson = null,
        string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        return new AuditWriteRequest(
            TenantId: tenantId,
            ActorUserId: actorUserId,
            ActorMembershipId: actorMembershipId,
            PlatformAdminUserId: null,
            Action: action,
            EntityType: entityType,
            EntityId: entityId,
            BeforeJson: beforeJson,
            AfterJson: afterJson,
            Reason: reason,
            OccurredAtUtc: now,
            CorrelationId: AuditCorrelation.GetOrCreate(httpContext),
            ClientIp: httpContext.Connection.RemoteIpAddress?.ToString());
    }

    public static string ClientIp(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }
}
