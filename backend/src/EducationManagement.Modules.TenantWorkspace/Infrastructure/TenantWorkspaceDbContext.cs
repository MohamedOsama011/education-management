using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.TenantWorkspace.Infrastructure;

/// <summary>
/// Persistence boundary for Tenant Workspace: owns <c>tenants</c>. Migrations are applied at
/// deployment time by the dedicated migration runner (<c>DEF-15</c> / <c>DEF-T13</c>); this
/// context never creates schema at runtime.
/// </summary>
public sealed class TenantWorkspaceDbContext(DbContextOptions<TenantWorkspaceDbContext> options) : ModuleDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TenantWorkspaceDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
