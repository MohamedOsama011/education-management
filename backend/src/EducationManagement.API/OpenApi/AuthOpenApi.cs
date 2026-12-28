using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace EducationManagement.API.OpenApi;

/// <summary>
/// OpenAPI metadata: registers the Bearer security scheme and applies it only to protected
/// operations (session, password change, contact details). Public auth operations carry no
/// security requirement.
/// </summary>
public static class AuthOpenApi
{
    public const string BearerSchemeName = "Bearer";

    private static readonly string[] ProtectedPathFragments =
    [
        "/api/v1/auth/session",
        "/api/v1/auth/password/change",
        "/api/v1/account/contact-details",
    ];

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

    /// <summary>Adds the Bearer security scheme and per-operation requirements on protected paths.</summary>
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

            var requirement = new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerSchemeName, document)] = [],
            };

            foreach (var (path, pathItem) in document.Paths)
            {
                if (!ProtectedPathFragments.Any(fragment =>
                        string.Equals(path, fragment, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                foreach (var operation in (pathItem.Operations ?? new Dictionary<HttpMethod, OpenApiOperation>()).Values)
                {
                    operation.Security ??= [];
                    operation.Security.Add(requirement);
                }
            }

            return Task.CompletedTask;
        }
    }
}
