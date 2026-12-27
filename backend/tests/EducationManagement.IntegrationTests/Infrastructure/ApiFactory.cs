using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EducationManagement.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API host against a specific PostgreSQL connection string with synthetic
/// test-only auth settings (never production secrets). Rate limits default high so functional
/// tests are not throttled; security tests override them explicitly per factory instance.
/// </summary>
public sealed class ApiFactory(
    string connectionString,
    bool enablePublicRegistration = true,
    IReadOnlyDictionary<string, string?>? additionalSettings = null) : WebApplicationFactory<Program>
{
    internal const string TestSigningKey = "integration-test-only-signing-key-0123456789";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Auth:Jwt:Issuer", "education-management-tests");
        builder.UseSetting("Auth:Jwt:Audience", "education-management-tests");
        builder.UseSetting("Auth:Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");
        builder.UseSetting("Auth:PublicRegistration:Enabled", enablePublicRegistration ? "true" : "false");
        builder.UseSetting("Auth:RateLimiting:Register:PermitLimit", "100000");
        builder.UseSetting("Auth:RateLimiting:Login:PermitLimit", "100000");
        builder.UseSetting("Auth:RateLimiting:AuthCookie:PermitLimit", "100000");
        builder.UseSetting("Auth:RateLimiting:AuthSensitive:PermitLimit", "100000");
        builder.UseSetting("Auth:RateLimiting:Csrf:PermitLimit", "100000");

        if (additionalSettings is not null)
        {
            foreach (var (key, value) in additionalSettings)
            {
                builder.UseSetting(key, value);
            }
        }
    }
}
