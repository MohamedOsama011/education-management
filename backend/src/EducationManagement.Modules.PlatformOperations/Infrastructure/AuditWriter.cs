using EducationManagement.BuildingBlocks.Observability;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.PlatformOperations.Domain;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure;

/// <summary>
/// Append-only audit writer. Payloads are sanitized before insert so secrets and unnecessary
/// PII never reach <c>audit_logs</c>; no update/delete operation exists.
/// </summary>
public sealed class AuditWriter(PlatformOperationsDbContext context) : IAuditWriter
{
    public async Task<Guid> WriteAsync(AuditWriteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var entry = new AuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            ActorUserId = request.ActorUserId,
            ActorMembershipId = request.ActorMembershipId,
            PlatformAdminUserId = request.PlatformAdminUserId,
            Action = request.Action,
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            BeforeJson = SensitiveDataRedaction.SanitizeJson(request.BeforeJson),
            AfterJson = SensitiveDataRedaction.SanitizeJson(request.AfterJson),
            Reason = request.Reason is null ? null : SensitiveDataRedaction.RedactFreeText(request.Reason),
            OccurredAtUtc = request.OccurredAtUtc,
            CorrelationId = request.CorrelationId,
            ClientIp = System.Net.IPAddress.TryParse(request.ClientIp, out var parsedIp) ? parsedIp : null,
        };
        context.Set<AuditLog>().Add(entry);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entry.Id;
    }
}
