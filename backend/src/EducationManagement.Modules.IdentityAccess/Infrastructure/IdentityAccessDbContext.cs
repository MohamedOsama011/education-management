using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure;

/// <summary>
/// Persistence boundary for the IdentityAccess module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class IdentityAccessDbContext(DbContextOptions<IdentityAccessDbContext> options) : ModuleDbContext(options);
