using EFCore.NamingConventions;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.BuildingBlocks.Persistence;

/// <summary>
/// Base context for every module. It establishes the approved naming convention and the
/// per-module boundary without defining any entity, set property, or schema-creation behavior.
/// Migrations are applied only by the dedicated deployment-time migration runner
/// (<c>DEF-15</c> / <c>DEF-T13</c>), never at API startup and never as runtime DDL.
/// </summary>
public abstract class ModuleDbContext(DbContextOptions options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);

        optionsBuilder.UseSnakeCaseNamingConvention();
        optionsBuilder.AddInterceptors(AmbientTransactionCommandInterceptor.Instance);
        base.OnConfiguring(optionsBuilder);
    }
}
