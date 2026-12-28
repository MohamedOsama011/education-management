using EducationManagement.BuildingBlocks.Modules;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Application;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using EducationManagement.Modules.IdentityAccess.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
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
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDbContext<IdentityAccessDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });

        services.Configure<IdentityPasswordOptions>(configuration.GetSection(IdentityPasswordOptions.SectionName));
        services.Configure<JwtAccessTokenOptions>(configuration.GetSection(JwtAccessTokenOptions.SectionName));
        services.Configure<RefreshTokenOptionsSettings>(configuration.GetSection(RefreshTokenOptionsSettings.SectionName));

        services.AddScoped<IUserIdentifierPolicy, UserIdentifierPolicy>();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IUserProvisioner, UserProvisioningService>();
        services.AddScoped<IMembershipDirectory, MembershipDirectory>();
        services.AddScoped<IMembershipProvisioner, MembershipProvisioner>();
        services.AddScoped<IAccessTokenService, AccessTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<IAccountEligibilityService>(provider => (IAccountEligibilityService)provider.GetRequiredService<ILoginService>());
        services.AddScoped<IPasswordChangeService, PasswordChangeService>();
        services.AddScoped<IContactDetailsService, ContactDetailsService>();
        services.AddScoped<IUserDeactivationService, UserDeactivationService>();

        // ASP.NET Core Identity over the custom store only: no default EF Identity stores,
        // no AspNet* tables, no optional stores for absent tables.
        services.AddIdentityCore<User>(options =>
            {
                var password = configuration.GetSection(IdentityPasswordOptions.SectionName);
                options.Password.RequiredLength = ReadInt(password["MinimumLength"], defaultValue: 12);
                options.Password.RequireUppercase = ReadBool(password["RequireUppercase"], defaultValue: true);
                options.Password.RequireLowercase = ReadBool(password["RequireLowercase"], defaultValue: true);
                options.Password.RequireDigit = ReadBool(password["RequireDigit"], defaultValue: true);
                options.Password.RequireNonAlphanumeric = ReadBool(password["RequireNonAlphanumeric"], defaultValue: true);
                options.User.RequireUniqueEmail = false;
            })
            .AddUserStore<ApprovedUserStore>();
    }

    private static int ReadInt(string? value, int defaultValue) =>
        int.TryParse(value, out var parsed) && parsed > 0 ? parsed : defaultValue;

    private static bool ReadBool(string? value, bool defaultValue) =>
        bool.TryParse(value, out var parsed) ? parsed : defaultValue;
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
