using EducationManagement.BuildingBlocks.Observability;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EducationManagement.UnitTests.Observability;

public sealed class CorrelationIdTests
{
    [Theory]
    [InlineData("abc-123_DEF.456")]
    [InlineData("A")]
    [InlineData("0123456789abcdef0123456789abcdef")]
    public async Task Valid_value_is_accepted_and_echoed(string value)
    {
        var context = await InvokeAsync(value);

        Assert.Equal(value, context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
        Assert.Equal(value, context.Items[CorrelationIdMiddleware.ItemKey]);
    }

    [Fact]
    public async Task Missing_header_generates_identifier()
    {
        var context = await InvokeAsync();

        var value = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.True(CorrelationIdMiddleware.IsValid(value));
        Assert.Equal(value, context.TraceIdentifier);
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("slash/not-allowed")]
    [InlineData("semi;colon")]
    public async Task Invalid_characters_generate_identifier(string value)
    {
        var context = await InvokeAsync(value);

        var echoed = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.NotEqual(value, echoed);
        Assert.True(CorrelationIdMiddleware.IsValid(echoed));
    }

    [Fact]
    public async Task Value_longer_than_sixty_four_characters_generates_identifier()
    {
        var value = new string('a', 65);

        var context = await InvokeAsync(value);

        var echoed = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.NotEqual(value, echoed);
        Assert.True(CorrelationIdMiddleware.IsValid(echoed));
    }

    [Fact]
    public async Task Multiple_header_values_generate_identifier()
    {
        var context = await InvokeAsync("first", "second");

        var echoed = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.NotEqual("first,second", echoed);
        Assert.True(CorrelationIdMiddleware.IsValid(echoed));
    }

    private static async Task<HttpContext> InvokeAsync(params string[] headerValues)
    {
        var context = new DefaultHttpContext();
        foreach (var value in headerValues)
        {
            context.Request.Headers.Append(CorrelationIdMiddleware.HeaderName, value);
        }

        var middleware = new CorrelationIdMiddleware(
            static _ => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        await middleware.InvokeAsync(context);
        return context;
    }
}
