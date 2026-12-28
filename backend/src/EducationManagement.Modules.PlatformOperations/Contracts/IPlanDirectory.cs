namespace EducationManagement.Modules.PlatformOperations.Contracts;

/// <summary>Safe public view of the single approved plan.</summary>
public sealed record PlanSummary(Guid Id, string Code, int TrialDays);

/// <summary>Read contract for the single approved active Release 1 plan.</summary>
public interface IPlanDirectory
{
    /// <summary>Gets the single active plan, or <see langword="null"/> when missing/inactive.</summary>
    Task<PlanSummary?> GetActivePlanAsync(CancellationToken cancellationToken = default);
}
