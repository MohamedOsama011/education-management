using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure;

/// <summary>
/// Persistence boundary for the PlatformOperations module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class PlatformOperationsDbContext(DbContextOptions<PlatformOperationsDbContext> options) : ModuleDbContext(options);
