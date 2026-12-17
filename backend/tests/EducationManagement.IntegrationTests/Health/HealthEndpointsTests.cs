using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Health;

[Trait("Category", "Integration")]
public sealed class HealthEndpointsTests
{
    private const string CorrelationHeader = "X-Correlation-ID";

    [Fact]
    public async Task Liveness_is_healthy_and_has_no_dependency_requirement()
    {
        await using var factory = new ApiFactory(TestDatabase.UnreachableConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Readiness_is_healthy_when_database_is_reachable()
    {
        await using var factory = new ApiFactory(TestDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Readiness_reports_unhealthy_within_five_seconds_while_liveness_stays_healthy()
    {
        await using var factory = new ApiFactory(TestDatabase.UnreachableConnectionString);
        using var client = factory.CreateClient();

        var stopwatch = Stopwatch.StartNew();
        using var readiness = await client.GetAsync("/api/v1/health/ready", TestContext.Current.CancellationToken);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, readiness.StatusCode);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"Readiness took {stopwatch.Elapsed}.");
        Assert.Equal("Unhealthy", await readiness.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        using var liveness = await client.GetAsync("/api/v1/health/live", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, liveness.StatusCode);
    }

    [Fact]
    public async Task Health_response_never_discloses_connection_detail()
    {
        await using var factory = new ApiFactory(TestDatabase.UnreachableConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health/ready", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("Host", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("education_management", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Valid_correlation_id_is_echoed()
    {
        await using var factory = new ApiFactory(TestDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health/live");
        request.Headers.Add(CorrelationHeader, "test-correlation-123");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("test-correlation-123", response.Headers.GetValues(CorrelationHeader).Single());
    }

    [Fact]
    public async Task Invalid_correlation_id_is_replaced_but_request_succeeds()
    {
        await using var factory = new ApiFactory(TestDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health/live");
        request.Headers.TryAddWithoutValidation(CorrelationHeader, "not valid!");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var echoed = response.Headers.GetValues(CorrelationHeader).Single();
        Assert.NotEqual("not valid!", echoed);
        Assert.Equal(32, echoed.Length);
    }

    [Fact]
    public async Task Unknown_api_route_returns_problem_details()
    {
        await using var factory = new ApiFactory(TestDatabase.ConnectionString);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await client.GetAsync("/api/v1/does-not-exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("RESOURCE_NOT_FOUND", body, StringComparison.Ordinal);
    }
}
