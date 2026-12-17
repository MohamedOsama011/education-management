using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.Attendance.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.Attendance;

/// <summary>Registration contract for the Attendance module.</summary>
public sealed class AttendanceModule : IModuleRegistration
{
    public string ModuleName => "Attendance";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<AttendanceDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
    }
}

/// <summary>Composition-root entry point for the Attendance module.</summary>
public static class AttendanceModuleExtensions
{
    public static IServiceCollection AddAttendanceModule(this IServiceCollection services, IConfiguration configuration)
    {
        new AttendanceModule().Register(services, configuration);
        return services;
    }
}
