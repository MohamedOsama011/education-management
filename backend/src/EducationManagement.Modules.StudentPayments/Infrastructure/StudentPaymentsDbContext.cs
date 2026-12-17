using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.StudentPayments.Infrastructure;

/// <summary>
/// Persistence boundary for the StudentPayments module. No entity, table, or migration exists in this sprint;
/// migration generation is deferred by DEF-T13.
/// </summary>
public sealed class StudentPaymentsDbContext(DbContextOptions<StudentPaymentsDbContext> options) : ModuleDbContext(options);
