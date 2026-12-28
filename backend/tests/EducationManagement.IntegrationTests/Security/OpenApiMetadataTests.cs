using System.Net;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Security;

/// <summary>
/// T079: the OpenAPI document serializes the Bearer scheme, applies it only to protected
/// operations, and documents response DTOs plus stable ProblemDetails error responses.
/// </summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class OpenApiMetadataTests(AuthDatabaseFixture fixture)
{
    [Fact]
    public async Task Openapi_document_has_bearer_scheme_on_protected_operations_only()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await AuthFlows.ReadJsonAsync(response, token);

        var schemes = document.GetProperty("components").GetProperty("securitySchemes");
        var bearer = schemes.GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());

        var paths = document.GetProperty("paths");
        Assert.True(Operation(paths, "/api/v1/auth/session", "get").TryGetProperty("security", out _));
        Assert.True(Operation(paths, "/api/v1/auth/password/change", "post").TryGetProperty("security", out _));
        Assert.True(Operation(paths, "/api/v1/account/contact-details", "patch").TryGetProperty("security", out _));

        Assert.False(Operation(paths, "/api/v1/auth/login", "post").TryGetProperty("security", out _));
        Assert.False(Operation(paths, "/api/v1/auth/register", "post").TryGetProperty("security", out _));
        Assert.False(Operation(paths, "/api/v1/auth/csrf", "get").TryGetProperty("security", out _));
        Assert.False(Operation(paths, "/api/v1/auth/refresh", "post").TryGetProperty("security", out _));
        Assert.False(Operation(paths, "/api/v1/auth/logout", "post").TryGetProperty("security", out _));
    }

    [Fact]
    public async Task Openapi_document_describes_response_dtos_and_error_codes()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json", token);
        var document = await AuthFlows.ReadJsonAsync(response, token);
        var paths = document.GetProperty("paths");

        var loginResponses = Operation(paths, "/api/v1/auth/login", "post").GetProperty("responses");
        Assert.Contains("AuthSessionResponse", loginResponses.GetProperty("200").GetRawText(), StringComparison.Ordinal);
        Assert.Contains("ProblemDetails", loginResponses.GetProperty("401").GetRawText(), StringComparison.Ordinal);

        var sessionResponses = Operation(paths, "/api/v1/auth/session", "get").GetProperty("responses");
        Assert.Contains("SessionResponse", sessionResponses.GetProperty("200").GetRawText(), StringComparison.Ordinal);

        var schemas = document.GetProperty("components").GetProperty("schemas");
        Assert.True(schemas.TryGetProperty("LoginMembershipResponse", out var loginMembership));
        Assert.False(loginMembership.GetRawText().Contains("joinedAtUtc", StringComparison.Ordinal));
        Assert.True(schemas.TryGetProperty("MembershipSummaryResponse", out var sessionMembership));
        Assert.Contains("joinedAtUtc", sessionMembership.GetRawText(), StringComparison.Ordinal);
    }

    private static System.Text.Json.JsonElement Operation(
        System.Text.Json.JsonElement paths, string path, string method) =>
        paths.GetProperty(path).GetProperty(method);
}
