namespace EducationManagement.Modules.TenantWorkspace.Domain;

/// <summary>Approved Tenant access-state values.</summary>
public static class TenantAccessStates
{
    public const string Full = "Full";

    public const string ReadOnly = "ReadOnly";

    public const string Suspended = "Suspended";
}

/// <summary>
/// Teacher workspace mapped to <c>tenants</c>. <see cref="OwnerUserId"/> references
/// <c>users.id</c> through the approved cross-module database foreign key (no code navigation).
/// </summary>
public sealed class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OwnerUserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string TimeZoneId { get; set; } = "Africa/Cairo";

    public int DefaultLateGraceMinutes { get; set; }

    public string AccessState { get; set; } = TenantAccessStates.Full;

    public DateTimeOffset? AccessStateChangedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}
