namespace EducationManagement.Modules.PlatformOperations.Domain;

/// <summary>
/// Single approved Release 1 plan mapped to <c>plans</c> (reference data; no plan-management
/// endpoint exists in this slice).
/// </summary>
public sealed class Plan
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal MonthlyPrice { get; set; }

    public string Currency { get; set; } = "EGP";

    public int TrialDays { get; set; } = 14;

    public int GraceDays { get; set; } = 7;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}
