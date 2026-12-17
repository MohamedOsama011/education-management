using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.AcademicManagement.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.AcademicManagement;

/// <summary>Registration contract for the AcademicManagement module.</summary>
public sealed class AcademicManagementModule : IModuleRegistration
{
    public string ModuleName => "AcademicManagement";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<AcademicManagementDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
    }
}

/// <summary>Composition-root entry point for the AcademicManagement module.</summary>
public static class AcademicManagementModuleExtensions
{
    public static IServiceCollection AddAcademicManagementModule(this IServiceCollection services, IConfiguration configuration)
    {
        new AcademicManagementModule().Register(services, configuration);
        return services;
    }
}
