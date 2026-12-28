using System.Net;
using System.Net.Http.Json;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Security;

/// <summary>
/// US6 absence/launch-gate checks: no recovery/OTP endpoints exist, and public registration
/// stays unexposed while the DEF-08/DEF-T06 launch gate is disabled (the default).
/// </summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class RecoveryAndLaunchGateTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Registration_is_not_exposed_when_launch_gate_disabled()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString, enablePublicRegistration: false);
        using var client = AuthFlows.CreateCookieClient(factory);

        using var response = await AuthFlows.RegisterAsync(client, AuthFlows.NewEmail(), null, token);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("RESOURCE_NOT_FOUND",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
    }

    [Theory]
    [InlineData("/api/v1/auth/forgot-password")]
    [InlineData("/api/v1/auth/reset-password")]
    [InlineData("/api/v1/auth/recover")]
    [InlineData("/api/v1/auth/otp")]
    [InlineData("/api/v1/auth/verify")]
    [InlineData("/api/v1/auth/request-reset")]
    public async Task No_self_service_recovery_or_otp_endpoint_exists(string path)
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);

        using var post = await client.PostAsJsonAsync(path, new { }, token);
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);

        using var get = await client.GetAsync(path, token);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }
}
