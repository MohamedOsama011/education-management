namespace EducationManagement.Modules.PlatformOperations.Contracts;

/// <summary>Stable audit action names for auth/account security events.</summary>
public static class AuditActions
{
    public const string AccountCreated = "AuthAccountCreated";

    public const string LoginSucceeded = "AuthLoginSucceeded";

    public const string Logout = "AuthLogout";

    public const string RefreshTokenReuseDetected = "AuthRefreshTokenReuseDetected";

    public const string RefreshTokenRevoked = "AuthRefreshTokenRevoked";

    public const string PasswordChanged = "AuthPasswordChanged";

    public const string ContactChanged = "AuthContactChanged";
}

/// <summary>Append-only audit write request. Payloads must already exclude secrets.</summary>
public sealed record AuditWriteRequest(
    Guid? TenantId,
    Guid? ActorUserId,
    Guid? ActorMembershipId,
    Guid? PlatformAdminUserId,
    string Action,
    string EntityType,
    Guid? EntityId,
    string? BeforeJson,
    string? AfterJson,
    string? Reason,
    DateTimeOffset OccurredAtUtc,
    Guid? CorrelationId,
    string? ClientIp);

/// <summary>
/// Append-only audit contract. No update or delete operation exists; payloads are sanitized
/// again on write so secrets/PII never reach <c>audit_logs</c>.
/// </summary>
public interface IAuditWriter
{
    Task<Guid> WriteAsync(AuditWriteRequest request, CancellationToken cancellationToken = default);
}
