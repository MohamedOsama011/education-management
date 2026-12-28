using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EducationManagement.IntegrationTests.Infrastructure;

/// <summary>Shared synthetic-data HTTP flows for auth integration tests (no real personal data).</summary>
public static class AuthFlows
{
    public const string ValidPassword = "Str0ng!Passw0rd";

    public const string NewPassword = "An0ther!Passw0rd";

    public static string NewEmail() => $"teacher-{Guid.NewGuid():N}@example.com";

    public static string NewPhone()
    {
        var bytes = Guid.NewGuid().ToByteArray();
        var subscriber = (Math.Abs(BitConverter.ToInt32(bytes, 0)) % 100_000_000).ToString("D8");
        var prefixDigit = (bytes[4] % 4) switch { 0 => '0', 1 => '1', 2 => '2', _ => '5' };
        return $"01{prefixDigit}{subscriber}";
    }

    public static HttpClient CreateCookieClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    public static async Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string? email,
        string? phone,
        CancellationToken cancellationToken = default,
        string password = ValidPassword,
        string tenantName = "Synthetic Studio")
    {
        return await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new Dictionary<string, object?>
            {
                ["email"] = email,
                ["phone"] = phone,
                ["password"] = password,
                ["tenantName"] = tenantName,
            },
            cancellationToken).ConfigureAwait(false);
    }

    public static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string identifier,
        string password = ValidPassword,
        CancellationToken cancellationToken = default)
    {
        return await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identifier, password },
            cancellationToken).ConfigureAwait(false);
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken = default)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        return document.RootElement.Clone();
    }

    public static string? ErrorCode(JsonElement problem) =>
        problem.TryGetProperty("code", out var code) ? code.GetString() : null;

    /// <summary>A registered user logged in on a cookie-aware client with Bearer + CSRF state.</summary>
    public sealed record AuthenticatedSession(
        HttpClient Client,
        string AccessToken,
        string CsrfToken,
        Guid UserId,
        Guid TenantId,
        Guid MembershipId,
        string Email,
        string Phone,
        JsonElement RegisterBody,
        JsonElement LoginBody);

    public static async Task<AuthenticatedSession> CreateAuthenticatedSessionAsync(
        WebApplicationFactory<Program> factory,
        CancellationToken cancellationToken = default,
        string? email = null,
        string? phone = null,
        string password = ValidPassword)
    {
        var client = CreateCookieClient(factory);
        var resolvedEmail = email ?? NewEmail();
        var resolvedPhone = phone ?? NewPhone();

        using var registerResponse = await RegisterAsync(client, resolvedEmail, resolvedPhone, cancellationToken, password: password)
            .ConfigureAwait(false);
        AssertRegisterSucceeded(registerResponse);
        var registerBody = await ReadJsonAsync(registerResponse, cancellationToken).ConfigureAwait(false);

        using var loginResponse = await LoginAsync(client, resolvedEmail, password, cancellationToken).ConfigureAwait(false);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginBody = await ReadJsonAsync(loginResponse, cancellationToken).ConfigureAwait(false);

        var accessToken = loginBody.GetProperty("accessToken").GetString()!;
        var csrfToken = loginBody.GetProperty("csrfToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return new AuthenticatedSession(
            client,
            accessToken,
            csrfToken,
            registerBody.GetProperty("user").GetProperty("id").GetGuid(),
            registerBody.GetProperty("tenant").GetProperty("id").GetGuid(),
            registerBody.GetProperty("membership").GetProperty("id").GetGuid(),
            resolvedEmail,
            resolvedPhone,
            registerBody,
            loginBody);
    }

    public static void AssertRegisterSucceeded(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new Xunit.Sdk.XunitException(
                $"Registration failed with {(int)response.StatusCode}: {response.Content.ReadAsStringAsync().GetAwaiter().GetResult()}");
        }
    }

    public static HttpRequestMessage CsrfPost(string path, string csrfToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-CSRF-TOKEN", csrfToken);
        return request;
    }
}
