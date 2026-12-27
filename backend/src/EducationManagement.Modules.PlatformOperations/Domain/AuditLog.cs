namespace EducationManagement.Modules.PlatformOperations.Domain;

/// <summary>
/// Append-only security audit record mapped to <c>audit_logs</c>. Cross-module references are
/// stored by value (database foreign keys only, no navigation properties); secrets and
/// unnecessary PII are redacted before insert.
/// </summary>
public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? TenantId { get; set; }

    public Guid? ActorUserId { get; set; }

    public Guid? ActorMembershipId { get; set; }

    public Guid? PlatformAdminUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public string? BeforeJson { get; set; }

    public string? AfterJson { get; set; }

    public string? Reason { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }

    public Guid? CorrelationId { get; set; }

    public System.Net.IPAddress? ClientIp { get; set; }
}
