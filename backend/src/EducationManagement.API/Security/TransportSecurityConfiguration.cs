using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace EducationManagement.API.Security;

/// <summary>
/// Transport hardening applied outside local Development: HTTPS redirection (deployed
/// environments require HTTPS; auth cookies are Secure by validated configuration).
/// </summary>
public static class TransportSecurityConfiguration
{
    public static WebApplication ApplyTransportSecurity(this WebApplication app, IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(environment);

        if (!environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        return app;
    }
}
