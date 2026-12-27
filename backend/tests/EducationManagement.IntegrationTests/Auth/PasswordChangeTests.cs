using System.Net;
using System.Net.Http.Json;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US5 password change: current-password gate, policy, token revocation, audit.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class PasswordChangeTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Correct_current_password_changes_password_and_revokes_tokens()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var response = await session.Client.PostAsJsonAsync(
            "/api/v1/auth/password/change",
            new { currentPassword = AuthFlows.ValidPassword, newPassword = AuthFlows.NewPassword },
            token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var plain = AuthFlows.CreateCookieClient(factory);
        using var oldLogin = await AuthFlows.LoginAsync(plain, session.Email, AuthFlows.ValidPassword, token);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        using var newLogin = await AuthFlows.LoginAsync(plain, session.Email, AuthFlows.NewPassword, token);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthPasswordChanged' AND actor_user_id=@p1",
            token, session.UserId));
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE actor_user_id=@p1 AND (COALESCE(after_json::text,'') LIKE '%'||@p2||'%' OR COALESCE(before_json::text,'') LIKE '%'||@p2||'%')",
            token, session.UserId, AuthFlows.NewPassword));
    }

    [Fact]
    public async Task Wrong_current_password_and_policy_failure_change_nothing()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var hashBefore = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT password_hash FROM users WHERE id=@p1", token, session.UserId);

        using var wrong = await session.Client.PostAsJsonAsync(
            "/api/v1/auth/password/change",
            new { currentPassword = "WrongCurrent1!", newPassword = AuthFlows.NewPassword },
            token);
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal("CURRENT_PASSWORD_INVALID",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(wrong, token)));

        using var weak = await session.Client.PostAsJsonAsync(
            "/api/v1/auth/password/change",
            new { currentPassword = AuthFlows.ValidPassword, newPassword = "weak" },
            token);
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal("PASSWORD_POLICY_VIOLATION",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(weak, token)));

        var hashAfter = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT password_hash FROM users WHERE id=@p1", token, session.UserId);
        Assert.Equal(hashBefore, hashAfter);
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='PasswordChanged'",
            token, session.UserId));
    }
}
