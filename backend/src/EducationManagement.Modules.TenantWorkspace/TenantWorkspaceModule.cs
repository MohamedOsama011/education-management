using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.TenantWorkspace.Application;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.TenantWorkspace;

/// <summary>Registration contract for the TenantWorkspace module.</summary>
public sealed class TenantWorkspaceModule : IModuleRegistration
{
    public string ModuleName => "TenantWorkspace";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDbContext<TenantWorkspaceDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
        services.AddScoped<ITenantDirectory, TenantDirectory>();
        services.AddScoped<ITenantProvisioner, TenantProvisioner>();
    }
}

/// <summary>Composition-root entry point for the TenantWorkspace module.</summary>
public static class TenantWorkspaceModuleExtensions
{
    public static IServiceCollection AddTenantWorkspaceModule(this IServiceCollection services, IConfiguration configuration)
    {
        new TenantWorkspaceModule().Register(services, configuration);
        return services;
    }
}
