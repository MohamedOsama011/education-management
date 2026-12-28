using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.PlatformOperations.Domain;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.PlatformOperations.Application;

/// <summary>Creates the signup <c>Trial</c> subscription (exactly 14 days) in the caller's transaction.</summary>
public sealed class SubscriptionProvisioner(PlatformOperationsDbContext context) : ISubscriptionProvisioner
{
    public async Task<SubscriptionSummary> CreateTrialAsync(
        Guid tenantId,
        Guid planId,
        Guid subscriptionId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var subscription = new TenantSubscription
        {
            Id = subscriptionId,
            TenantId = tenantId,
            PlanId = planId,
            Status = SubscriptionStatuses.Trial,
            TrialStartsAtUtc = now,
            TrialEndsAtUtc = now.AddDays(14),
            CurrentPeriodStartsAtUtc = null,
            CurrentPeriodEndsAtUtc = null,
            GraceEndsAtUtc = null,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        context.Set<TenantSubscription>().Add(subscription);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new SubscriptionSummary(
            subscription.Id,
            subscription.TenantId,
            subscription.PlanId,
            subscription.Status,
            subscription.TrialStartsAtUtc,
            subscription.TrialEndsAtUtc);
    }
}
