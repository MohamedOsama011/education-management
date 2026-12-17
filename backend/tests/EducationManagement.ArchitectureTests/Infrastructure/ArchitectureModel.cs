using System.Reflection;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.AcademicManagement;
using EducationManagement.Modules.Attendance;
using EducationManagement.Modules.IdentityAccess;
using EducationManagement.Modules.PlatformOperations;
using EducationManagement.Modules.Scheduling;
using EducationManagement.Modules.StudentPayments;
using EducationManagement.Modules.TenantWorkspace;
using Assembly = System.Reflection.Assembly;

namespace EducationManagement.ArchitectureTests.Infrastructure;

/// <summary>Loads the production assemblies once so every architecture suite inspects the same model.</summary>
internal static class ArchitectureModel
{
    internal static readonly Assembly Api = typeof(Program).Assembly;

    internal static readonly Assembly BuildingBlocks = typeof(ModuleDbContext).Assembly;

    internal static readonly IReadOnlyList<Assembly> Modules =
    [
        typeof(IdentityAccessModule).Assembly,
        typeof(TenantWorkspaceModule).Assembly,
        typeof(AcademicManagementModule).Assembly,
        typeof(SchedulingModule).Assembly,
        typeof(AttendanceModule).Assembly,
        typeof(StudentPaymentsModule).Assembly,
        typeof(PlatformOperationsModule).Assembly,
    ];

    internal static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies([Api, BuildingBlocks, .. Modules])
        .Build();
}

