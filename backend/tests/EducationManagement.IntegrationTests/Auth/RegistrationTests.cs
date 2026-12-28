using System.Net;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US1: atomic registration, canonicalization, conflicts, plan-missing safe failure.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class RegistrationTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Register_with_email_creates_atomic_trial_graph()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);
        var email = AuthFlows.NewEmail();

        using var response = await AuthFlows.RegisterAsync(client, email, null, token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

        var body = await AuthFlows.ReadJsonAsync(response, token);
        var userId = body.GetProperty("user").GetProperty("id").GetGuid();
        var tenantId = body.GetProperty("tenant").GetProperty("id").GetGuid();
        Assert.Equal("Full", body.GetProperty("tenant").GetProperty("accessState").GetString());
        Assert.Equal("Africa/Cairo", body.GetProperty("tenant").GetProperty("timeZoneId").GetString());
        Assert.Equal(0, body.GetProperty("tenant").GetProperty("defaultLateGraceMinutes").GetInt32());
        Assert.Equal("Owner", body.GetProperty("membership").GetProperty("membershipType").GetString());
        Assert.Equal("Active", body.GetProperty("membership").GetProperty("status").GetString());
        Assert.Equal("Trial", body.GetProperty("subscription").GetProperty("status").GetString());

        var trialStart = body.GetProperty("subscription").GetProperty("trialStartsAtUtc").GetDateTimeOffset();
        var trialEnd = body.GetProperty("subscription").GetProperty("trialEndsAtUtc").GetDateTimeOffset();
        Assert.Equal(TimeSpan.FromDays(14), trialEnd - trialStart);

        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE id=@p1", token, userId));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM tenants WHERE id=@p1 AND owner_user_id=@p2 AND access_state='Full' AND time_zone_id='Africa/Cairo' AND default_late_grace_minutes=0",
            token, tenantId, userId));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM tenant_memberships WHERE tenant_id=@p1 AND user_id=@p2 AND membership_type='Owner' AND status='Active'",
            token, tenantId, userId));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM tenant_subscriptions WHERE tenant_id=@p1 AND status='Trial' AND current_period_starts_at_utc IS NULL",
            token, tenantId));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthAccountCreated' AND actor_user_id=@p1 AND tenant_id=@p2",
            token, userId, tenantId));

        // Registration issues no session cookies/tokens.
        Assert.DoesNotContain(response.Headers, header => header.Key == "Set-Cookie");
        Assert.DoesNotContain(AuthFlows.ValidPassword, await response.Content.ReadAsStringAsync(token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Register_with_phone_and_with_both_canonicalizes()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);

        using (var client = AuthFlows.CreateCookieClient(factory))
        {
            var phone = AuthFlows.NewPhone();
            using var response = await AuthFlows.RegisterAsync(client, null, phone, token);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var userId = (await AuthFlows.ReadJsonAsync(response, token)).GetProperty("user").GetProperty("id").GetGuid();
            var normalized = await Sql.ScalarAsync<string>(ConnectionString,
                "SELECT normalized_phone FROM users WHERE id=@p1", token, userId);
            Assert.Equal("20" + phone[1..], normalized);
        }

        using (var client = AuthFlows.CreateCookieClient(factory))
        {
            var email = AuthFlows.NewEmail();
            var phone = AuthFlows.NewPhone();
            using var response = await AuthFlows.RegisterAsync(client, $"  {email}  ", $"+20 {phone[1..3]}-{phone[3..]}", token);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var body = await AuthFlows.ReadJsonAsync(response, token);
            var userId = body.GetProperty("user").GetProperty("id").GetGuid();
            var normalizedEmail = await Sql.ScalarAsync<string>(ConnectionString,
                "SELECT normalized_email FROM users WHERE id=@p1", token, userId);
            Assert.Equal(email.ToUpperInvariant(), normalizedEmail);
        }
    }

    [Fact]
    public async Task Duplicate_normalized_identifier_returns_stable_non_enumerating_conflict()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);
        var email = AuthFlows.NewEmail();

        using var first = await AuthFlows.RegisterAsync(client, email, null, token);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var duplicate = await AuthFlows.RegisterAsync(client, email.ToUpperInvariant(), null, token);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await AuthFlows.ReadJsonAsync(duplicate, token);
        Assert.Equal("IDENTIFIER_CONFLICT", AuthFlows.ErrorCode(problem));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE normalized_email=@p1", token, email.ToUpperInvariant()));
    }

    [Fact]
    public async Task Missing_or_malformed_identifiers_and_weak_password_fail_validation()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);

        using var neither = await AuthFlows.RegisterAsync(client, null, null, token);
        Assert.Equal(HttpStatusCode.BadRequest, neither.StatusCode);
        Assert.Equal("VALIDATION_FAILED", AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(neither, token)));

        using var malformed = await AuthFlows.RegisterAsync(client, "not-an-email", null, token);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);

        using var empty = await AuthFlows.RegisterAsync(client, "   ", "", token);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        using var weak = await AuthFlows.RegisterAsync(client, AuthFlows.NewEmail(), null, token, password: "weak");
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal("PASSWORD_POLICY_VIOLATION", AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(weak, token)));
    }

    [Fact]
    public async Task Missing_active_plan_fails_safely_without_partial_rows()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);
        var email = AuthFlows.NewEmail();

        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE plans SET is_active=false WHERE code='integration-single-plan'", token);
        try
        {
            using var response = await AuthFlows.RegisterAsync(client, email, null, token);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(0, await Sql.CountAsync(ConnectionString,
                "SELECT count(*) FROM users WHERE email=@p1", token, email));
        }
        finally
        {
            await Sql.ExecuteAsync(ConnectionString,
                "UPDATE plans SET is_active=true WHERE code='integration-single-plan'", token);
        }
    }
}
