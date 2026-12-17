using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.IdentityAccess;

/// <summary>Registration contract for the IdentityAccess module.</summary>
public sealed class IdentityAccessModule : IModuleRegistration
{
    public string ModuleName => "IdentityAccess";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<IdentityAccessDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
    }
}

/// <summary>Composition-root entry point for the IdentityAccess module.</summary>
public static class IdentityAccessModuleExtensions
{
    public static IServiceCollection AddIdentityAccessModule(this IServiceCollection services, IConfiguration configuration)
    {
        new IdentityAccessModule().Register(services, configuration);
        return services;
    }
}
