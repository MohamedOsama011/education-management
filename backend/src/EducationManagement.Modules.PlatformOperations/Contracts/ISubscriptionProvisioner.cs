namespace EducationManagement.Modules.PlatformOperations.Contracts;

/// <summary>Safe public view of a Tenant subscription.</summary>
public sealed record SubscriptionSummary(
    Guid Id,
    Guid TenantId,
    Guid PlanId,
    string Status,
    DateTimeOffset TrialStartsAtUtc,
    DateTimeOffset TrialEndsAtUtc);

/// <summary>Write contract for provisioning the signup Trial subscription.</summary>
public interface ISubscriptionProvisioner
{
    /// <summary>
    /// Creates the <c>Trial</c> subscription anchored at <paramref name="now"/> and ending exactly
    /// 14 days later. The caller owns the surrounding transaction.
    /// </summary>
    Task<SubscriptionSummary> CreateTrialAsync(
        Guid tenantId,
        Guid planId,
        Guid subscriptionId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
