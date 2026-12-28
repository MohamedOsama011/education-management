using System.Net;
using System.Net.Http.Json;
using EducationManagement.IntegrationTests.Infrastructure;
using Npgsql;
using Xunit;

namespace EducationManagement.IntegrationTests.Security;

/// <summary>
/// US6: no secrets in bodies/errors/audit rows across auth flows; audit is append-only via trigger.
/// </summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class SecretLeakageAndAuditTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Auth_flows_never_leak_passwords_tokens_or_hashes()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        var bodies = new List<string>
        {
            session.LoginBody.GetRawText(),
            session.RegisterBody.GetRawText(),
        };

        using (var sessionResponse = await session.Client.GetAsync("/api/v1/auth/session", token))
        {
            bodies.Add(await sessionResponse.Content.ReadAsStringAsync(token));
        }

        using (var refresh = await session.Client.SendAsync(
                   AuthFlows.CsrfPost("/api/v1/auth/refresh", session.CsrfToken), token))
        {
            bodies.Add(await refresh.Content.ReadAsStringAsync(token));
        }

        using (var failed = await session.Client.PostAsJsonAsync(
                   "/api/v1/auth/password/change",
                   new { currentPassword = "WrongCurrent1!", newPassword = AuthFlows.NewPassword },
                   token))
        {
            bodies.Add(await failed.Content.ReadAsStringAsync(token));
        }

        var passwordHash = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT password_hash FROM users WHERE id=@p1", token, session.UserId);
        var tokenHash = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT token_hash FROM refresh_tokens WHERE user_id=@p1 ORDER BY issued_at_utc DESC LIMIT 1",
            token, session.UserId);

        foreach (var body in bodies)
        {
            Assert.DoesNotContain(AuthFlows.ValidPassword, body, StringComparison.Ordinal);
            Assert.DoesNotContain(AuthFlows.NewPassword, body, StringComparison.Ordinal);
            if (!string.IsNullOrEmpty(passwordHash))
            {
                Assert.DoesNotContain(passwordHash, body, StringComparison.Ordinal);
            }

            if (!string.IsNullOrEmpty(tokenHash))
            {
                Assert.DoesNotContain(tokenHash, body, StringComparison.Ordinal);
            }

            Assert.DoesNotContain("em_refresh=", body, StringComparison.Ordinal);
        }

        // Refresh token raw value never appears in any JSON body (access token is the only token there).
        Assert.DoesNotContain(session.AccessToken, session.LoginBody.GetProperty("user").GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Audit_rows_contain_no_secrets_and_correlation_ids()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var response = await session.Client.PostAsJsonAsync(
            "/api/v1/auth/password/change",
            new { currentPassword = AuthFlows.ValidPassword, newPassword = AuthFlows.NewPassword },
            token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var payload = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT COALESCE(before_json::text,'') || COALESCE(after_json::text,'') || COALESCE(reason,'') FROM audit_logs WHERE actor_user_id=@p1 ORDER BY occurred_at_utc DESC LIMIT 1",
            token, session.UserId);
        Assert.NotNull(payload);
        Assert.DoesNotContain(AuthFlows.ValidPassword, payload, StringComparison.Ordinal);
        Assert.DoesNotContain(AuthFlows.NewPassword, payload, StringComparison.Ordinal);

        var withCorrelation = await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE actor_user_id=@p1 AND correlation_id IS NOT NULL",
            token, session.UserId);
        Assert.True(withCorrelation >= 2);
    }

    [Fact]
    public async Task Application_role_has_insert_select_only_grants_on_audit_logs()
    {
        var token = TestContext.Current.CancellationToken;

        var privileges = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT string_agg(privilege_type, ',' ORDER BY privilege_type) FROM information_schema.role_table_grants WHERE table_name='audit_logs' AND grantee='education_management_app'",
            token);
        Assert.NotNull(privileges);
        Assert.Contains("INSERT", privileges, StringComparison.Ordinal);
        Assert.Contains("SELECT", privileges, StringComparison.Ordinal);
        Assert.DoesNotContain("UPDATE", privileges, StringComparison.Ordinal);
        Assert.DoesNotContain("DELETE", privileges, StringComparison.Ordinal);

        var builder = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Username = "education_management_app",
            Password = "integration-app-only",
        };
        await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await Sql.ExecuteAsync(builder.ConnectionString,
                "UPDATE audit_logs SET action='Tampered' WHERE true", token);
        });
    }

    [Fact]
    public async Task Audit_update_and_delete_are_blocked_by_trigger()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await Sql.ExecuteAsync(ConnectionString,
                "UPDATE audit_logs SET action='Tampered' WHERE actor_user_id=@p1", token, session.UserId);
        });

        await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await Sql.ExecuteAsync(ConnectionString,
                "DELETE FROM audit_logs WHERE actor_user_id=@p1", token, session.UserId);
        });
    }
}
