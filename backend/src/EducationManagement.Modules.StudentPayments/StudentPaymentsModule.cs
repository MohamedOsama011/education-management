using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.Modules.StudentPayments.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationManagement.Modules.StudentPayments;

/// <summary>Registration contract for the StudentPayments module.</summary>
public sealed class StudentPaymentsModule : IModuleRegistration
{
    public string ModuleName => "StudentPayments";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<StudentPaymentsDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
    }
}

/// <summary>Composition-root entry point for the StudentPayments module.</summary>
public static class StudentPaymentsModuleExtensions
{
    public static IServiceCollection AddStudentPaymentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        new StudentPaymentsModule().Register(services, configuration);
        return services;
    }
}
