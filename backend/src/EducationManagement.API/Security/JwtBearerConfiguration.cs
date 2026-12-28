using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace EducationManagement.API.Security;

/// <summary>
/// JWT Bearer authentication for short-lived access tokens: issuer/audience/signature/lifetime
/// validated; tokens accepted only from the <c>Authorization: Bearer</c> header. Tenant
/// authorization is never taken from the token; it is resolved server-side per request.
/// </summary>
public static class JwtBearerConfiguration
{
    public static IServiceCollection AddAuthJwtBearer(this IServiceCollection services, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Jwt.SigningKey));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = options.Jwt.Issuer,
                    ValidAudience = options.Jwt.Audience,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                };
            });

        return services;
    }
}
