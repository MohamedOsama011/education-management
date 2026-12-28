using System.Net;
using System.Net.Http.Json;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US5 contact details: current password, canonicalization, non-enumerating conflict, no OTP side effects.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class ContactDetailsTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    private static HttpRequestMessage PatchContact(object body) => new(HttpMethod.Patch, "/api/v1/account/contact-details")
    {
        Content = JsonContent.Create(body),
    };

    [Fact]
    public async Task Contact_change_canonicalizes_and_keeps_tokens_valid()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var newPhone = AuthFlows.NewPhone();

        using var request = PatchContact(new
        {
            currentPassword = AuthFlows.ValidPassword,
            phone = $"+20 {newPhone[1..3]}-{newPhone[3..]}",
        });
        using var response = await session.Client.SendAsync(request, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await AuthFlows.ReadJsonAsync(response, token);
        // Response carries the stored (trimmed) value; the database holds the canonical form.
        Assert.Equal($"+20 {newPhone[1..3]}-{newPhone[3..]}", body.GetProperty("phone").GetString());

        var normalized = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT normalized_phone FROM users WHERE id=@p1", token, session.UserId);
        Assert.Equal("20" + newPhone[1..], normalized);

        // No refresh-token revocation merely for a contact change, and no new reason exists.
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_at_utc IS NOT NULL",
            token, session.UserId));

        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthContactChanged' AND actor_user_id=@p1",
            token, session.UserId));

        // Login with the new phone works.
        using var plain = AuthFlows.CreateCookieClient(factory);
        using var login = await AuthFlows.LoginAsync(plain, newPhone, cancellationToken: token);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Contact_change_requires_current_password_and_valid_identifiers()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var wrongPassword = PatchContact(new
        {
            currentPassword = "WrongCurrent1!",
            email = AuthFlows.NewEmail(),
        });
        using var wrongResponse = await session.Client.SendAsync(wrongPassword, token);
        Assert.Equal(HttpStatusCode.BadRequest, wrongResponse.StatusCode);
        Assert.Equal("CURRENT_PASSWORD_INVALID",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(wrongResponse, token)));

        using var malformed = PatchContact(new
        {
            currentPassword = AuthFlows.ValidPassword,
            email = "not-an-email",
        });
        using var malformedResponse = await session.Client.SendAsync(malformed, token);
        Assert.Equal(HttpStatusCode.BadRequest, malformedResponse.StatusCode);
        Assert.Equal("VALIDATION_FAILED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(malformedResponse, token)));

        using var empty = PatchContact(new { currentPassword = AuthFlows.ValidPassword });
        using var emptyResponse = await session.Client.SendAsync(empty, token);
        Assert.Equal(HttpStatusCode.BadRequest, emptyResponse.StatusCode);
    }

    [Fact]
    public async Task Conflicting_contact_returns_non_enumerating_conflict_without_mutation()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var a = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var b = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var request = PatchContact(new
        {
            currentPassword = AuthFlows.ValidPassword,
            email = b.Email.ToUpperInvariant(),
        });
        using var response = await a.Client.SendAsync(request, token);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("IDENTIFIER_CONFLICT",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));

        var aEmail = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT email FROM users WHERE id=@p1", token, a.UserId);
        Assert.Equal(a.Email, aEmail);
    }
}
