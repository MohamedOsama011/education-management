using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.Attendance.Infrastructure;

/// <summary>
/// Persistence boundary for the Attendance module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class AttendanceDbContext(DbContextOptions<AttendanceDbContext> options) : ModuleDbContext(options);
