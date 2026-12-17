using System.Text.Json;
using EducationManagement.BuildingBlocks.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EducationManagement.UnitTests.Errors;

public sealed class ProblemDetailsTests
{
    [Fact]
    public void Factory_sets_stable_type_status_instance_and_code()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/example/42";

        var problem = ApiProblemDetailsFactory.Create(
            context,
            StatusCodes.Status404NotFound,
            "RESOURCE_NOT_FOUND",
            "Resource not found",
            "The requested resource does not exist.");

        Assert.Equal("https://education-management/errors/resource-not-found", problem.Type);
        Assert.Equal("Resource not found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
        Assert.Equal("/api/v1/example/42", problem.Instance);
        Assert.Equal("RESOURCE_NOT_FOUND", problem.Extensions["code"]);
    }

    [Fact]
    public async Task Unhandled_exception_becomes_safe_problem_details()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/example";
        context.Response.Body = new MemoryStream();

        var handler = new ProblemDetailsExceptionHandler(NullLogger<ProblemDetailsExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("Host=secret-host;Password=secret"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        var cancellationToken = TestContext.Current.CancellationToken;
        using var document = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: cancellationToken);
        var root = document.RootElement;

        Assert.Equal(500, root.GetProperty("status").GetInt32());
        Assert.Equal("INTERNAL_ERROR", root.GetProperty("code").GetString());

        using var reader = new StreamReader(context.Response.Body);
        context.Response.Body.Position = 0;
        var payload = await reader.ReadToEndAsync(cancellationToken);
        Assert.DoesNotContain("secret-host", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", payload, StringComparison.Ordinal);
    }
}
