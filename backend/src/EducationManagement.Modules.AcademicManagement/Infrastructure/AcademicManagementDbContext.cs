using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.AcademicManagement.Infrastructure;

/// <summary>
/// Persistence boundary for the AcademicManagement module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class AcademicManagementDbContext(DbContextOptions<AcademicManagementDbContext> options) : ModuleDbContext(options);
