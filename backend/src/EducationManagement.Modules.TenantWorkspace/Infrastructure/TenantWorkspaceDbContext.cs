using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.TenantWorkspace.Infrastructure;

/// <summary>
/// Persistence boundary for the TenantWorkspace module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class TenantWorkspaceDbContext(DbContextOptions<TenantWorkspaceDbContext> options) : ModuleDbContext(options);
