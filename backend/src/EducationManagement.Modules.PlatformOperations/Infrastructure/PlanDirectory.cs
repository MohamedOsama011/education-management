using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.PlatformOperations.Domain;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure;

/// <summary>Reads the single active approved plan row (no plan-management surface).</summary>
public sealed class PlanDirectory(PlatformOperationsDbContext context) : IPlanDirectory
{
    public async Task<PlanSummary?> GetActivePlanAsync(CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var plan = await context.Set<Plan>().AsNoTracking()
            .Where(candidate => candidate.IsActive)
            .OrderBy(candidate => candidate.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        return plan is null ? null : new PlanSummary(plan.Id, plan.Code, plan.TrialDays);
    }
}
