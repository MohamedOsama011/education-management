using EFCore.NamingConventions;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.BuildingBlocks.Persistence;

/// <summary>
/// Base context for every module. It establishes the approved naming convention and the
/// per-module boundary without defining any entity, set property, or schema-creation behavior.
/// Migration generation is deferred by <c>DEF-T13</c>.
/// </summary>
public abstract class ModuleDbContext(DbContextOptions options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);

        optionsBuilder.UseSnakeCaseNamingConvention();
        base.OnConfiguring(optionsBuilder);
    }
}
