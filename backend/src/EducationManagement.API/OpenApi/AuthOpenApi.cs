using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace EducationManagement.API.OpenApi;

/// <summary>OpenAPI metadata: bearer scheme for protected auth/account endpoints (no secrets).</summary>
public static class AuthOpenApi
{
    public const string BearerSchemeName = "Bearer";

    public static IServiceCollection AddAuthOpenApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IOpenApiDocumentTransformer, BearerSecurityDocumentTransformer>();
        services.Configure<OpenApiOptions>(options =>
        {
            options.AddDocumentTransformer<BearerSecurityDocumentTransformer>();
        });
        return services;
    }

    /// <summary>Adds the Bearer security scheme and a global security requirement.</summary>
    public sealed class BearerSecurityDocumentTransformer : IOpenApiDocumentTransformer
    {
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(document);
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[BearerSchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Short-lived access token; send as Authorization: Bearer <token>.",
            };
            document.Security ??= [];
            document.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerSchemeName, document)] = [],
            });
            return Task.CompletedTask;
        }
    }
}
