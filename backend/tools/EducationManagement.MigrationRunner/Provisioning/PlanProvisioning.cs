using EducationManagement.Modules.PlatformOperations.Domain;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.MigrationRunner.Provisioning;

/// <summary>
/// Provisions the single approved Release 1 <c>plans</c> row. The exact plan code/name are
/// deployment-supplied values (approved documents fix price/currency/trial/grace but invent no
/// code or name), so nothing is guessed here: callers pass the approved code/name explicitly.
/// </summary>
public static class PlanProvisioning
{
    public const string ApprovedCurrency = "EGP";

    public const decimal ApprovedMonthlyPrice = 99.00m;

    public const int ApprovedTrialDays = 14;

    public const int ApprovedGraceDays = 7;

    public static async Task<Plan> EnsureSinglePlanAsync(
        PlatformOperationsDbContext context,
        string code,
        string name,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var existing = await context.Set<Plan>()
            .FirstOrDefaultAsync(plan => plan.Code == code, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            return existing;
        }

        var plan = new Plan
        {
            Id = Guid.NewGuid(),
            Code = code.Trim(),
            Name = name.Trim(),
            MonthlyPrice = ApprovedMonthlyPrice,
            Currency = ApprovedCurrency,
            TrialDays = ApprovedTrialDays,
            GraceDays = ApprovedGraceDays,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        context.Set<Plan>().Add(plan);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return plan;
    }
}
