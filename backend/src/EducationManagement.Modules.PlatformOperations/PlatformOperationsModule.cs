using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.PlatformOperations.Application;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.PlatformOperations;

/// <summary>Registration contract for the PlatformOperations module.</summary>
public sealed class PlatformOperationsModule : IModuleRegistration
{
    public string ModuleName => "PlatformOperations";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDbContext<PlatformOperationsDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
        services.AddScoped<IPlanDirectory, PlanDirectory>();
        services.AddScoped<ISubscriptionProvisioner, SubscriptionProvisioner>();
        services.AddScoped<IAuditWriter, AuditWriter>();
    }
}

/// <summary>Composition-root entry point for the PlatformOperations module.</summary>
public static class PlatformOperationsModuleExtensions
{
    public static IServiceCollection AddPlatformOperationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        new PlatformOperationsModule().Register(services, configuration);
        return services;
    }
}
