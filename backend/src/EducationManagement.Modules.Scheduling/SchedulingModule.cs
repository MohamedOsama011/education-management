using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.Scheduling.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.Scheduling;

/// <summary>Registration contract for the Scheduling module.</summary>
public sealed class SchedulingModule : IModuleRegistration
{
    public string ModuleName => "Scheduling";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<SchedulingDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
    }
}

/// <summary>Composition-root entry point for the Scheduling module.</summary>
public static class SchedulingModuleExtensions
{
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services, IConfiguration configuration)
    {
        new SchedulingModule().Register(services, configuration);
        return services;
    }
}
