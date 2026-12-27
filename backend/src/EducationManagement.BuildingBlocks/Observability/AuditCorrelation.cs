using Microsoft.AspNetCore.Http;

namespace EducationManagement.BuildingBlocks.Observability;

/// <summary>
/// Bridges the Sprint 1 string correlation header with the ERD <c>audit_logs.correlation_id</c>
/// UUID column. A valid UUID correlation header is reused; otherwise one request-scoped UUID is
/// generated and logged alongside the correlation string.
/// </summary>
public static class AuditCorrelation
{
    public const string ItemKey = "AuditCorrelationId";

    public static bool TryParseUuid(string? correlationId, out Guid uuid)
    {
        if (!string.IsNullOrWhiteSpace(correlationId)
            && Guid.TryParse(correlationId, out var parsed))
        {
            uuid = parsed;
            return true;
        }

        uuid = Guid.Empty;
        return false;
    }

    public static Guid ResolveUuid(string? correlationId) =>
        TryParseUuid(correlationId, out var uuid) ? uuid : Guid.NewGuid();

    public static Guid GetOrCreate(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Items.TryGetValue(ItemKey, out var value) && value is Guid existing)
        {
            return existing;
        }

        var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var item)
            && item is string itemValue
                ? itemValue
                : context.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();

        var auditCorrelationId = ResolveUuid(correlationId);
        context.Items[ItemKey] = auditCorrelationId;
        return auditCorrelationId;
    }
}
