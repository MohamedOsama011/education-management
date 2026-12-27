using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure;

/// <summary>
/// Persistence boundary for Identity &amp; Access: owns <c>users</c>, <c>refresh_tokens</c>, and
/// <c>tenant_memberships</c>. Migrations are applied at deployment time by the dedicated
/// migration runner (<c>DEF-15</c> / <c>DEF-T13</c>); this context never creates schema at runtime.
/// </summary>
public sealed class IdentityAccessDbContext(DbContextOptions<IdentityAccessDbContext> options) : ModuleDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityAccessDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
