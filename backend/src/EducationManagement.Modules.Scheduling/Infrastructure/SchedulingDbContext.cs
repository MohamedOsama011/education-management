using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.Scheduling.Infrastructure;

/// <summary>
/// Persistence boundary for the Scheduling module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class SchedulingDbContext(DbContextOptions<SchedulingDbContext> options) : ModuleDbContext(options);
