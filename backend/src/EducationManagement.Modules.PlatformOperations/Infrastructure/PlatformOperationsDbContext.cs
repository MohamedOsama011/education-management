using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure;

/// <summary>
/// Persistence boundary for Platform Operations: owns <c>plans</c>, <c>tenant_subscriptions</c>,
/// and append-only <c>audit_logs</c>. Migrations are applied at deployment time by the dedicated
/// migration runner (<c>DEF-15</c> / <c>DEF-T13</c>); this context never creates schema at runtime.
/// </summary>
public sealed class PlatformOperationsDbContext(DbContextOptions<PlatformOperationsDbContext> options) : ModuleDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlatformOperationsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
