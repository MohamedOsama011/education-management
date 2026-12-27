namespace EducationManagement.Modules.PlatformOperations.Domain;

/// <summary>Approved subscription status values. There is no <c>Cancelled</c> status.</summary>
public static class SubscriptionStatuses
{
    public const string Trial = "Trial";

    public const string Active = "Active";

    public const string GracePeriod = "GracePeriod";

    public const string ReadOnly = "ReadOnly";

    public static IReadOnlySet<string> All { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        Trial,
        Active,
        GracePeriod,
        ReadOnly,
    };
}

/// <summary>
/// A Tenant's single subscription mapped to <c>tenant_subscriptions</c>. Signup creates a
/// <c>Trial</c> anchored at account creation, ending exactly 14 days later.
/// </summary>
public sealed class TenantSubscription
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }

    public Guid PlanId { get; set; }

    public Plan Plan { get; set; } = null!;

    public string Status { get; set; } = SubscriptionStatuses.Trial;

    public DateTimeOffset TrialStartsAtUtc { get; set; }

    public DateTimeOffset TrialEndsAtUtc { get; set; }

    public DateTimeOffset? CurrentPeriodStartsAtUtc { get; set; }

    public DateTimeOffset? CurrentPeriodEndsAtUtc { get; set; }

    public DateTimeOffset? GraceEndsAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}
