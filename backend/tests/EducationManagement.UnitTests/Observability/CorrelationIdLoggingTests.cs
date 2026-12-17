using System.Collections.Concurrent;
using System.Text.Json;
using EducationManagement.BuildingBlocks.Observability;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;
using Serilog.Parsing;
using Xunit;

namespace EducationManagement.UnitTests.Observability;

/// <summary>
/// Proves the correlation identifier reaches structured log entries and the console output,
/// not only the response header (FR-019, SC-010).
/// </summary>
public sealed class CorrelationIdLoggingTests
{
    private const string CorrelationId = "trace-42";

    [Fact]
    public async Task Request_log_entries_carry_the_correlation_identifier()
    {
        var sink = new CapturingSink();
        using var serilog = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddSerilog(serilog, dispose: false));

        var requestLogger = loggerFactory.CreateLogger("EducationManagement.UnitTests.Request");
        var middleware = new CorrelationIdMiddleware(
            _ =>
            {
                requestLogger.LogInformation("Handled request");
                return Task.CompletedTask;
            },
            loggerFactory.CreateLogger<CorrelationIdMiddleware>());

        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = CorrelationId;

        await middleware.InvokeAsync(context);

        var logEvent = Assert.Single(sink.Events);
        Assert.True(logEvent.Properties.TryGetValue("CorrelationId", out var property));
        var scalar = Assert.IsType<ScalarValue>(property);
        Assert.Equal(CorrelationId, scalar.Value);
    }

    [Fact]
    public void Console_template_renders_the_correlation_identifier()
    {
        var template = ReadConsoleTemplate();

        Assert.Contains("{CorrelationId}", template, StringComparison.Ordinal);

        var logEvent = new LogEvent(
            DateTimeOffset.UnixEpoch,
            LogEventLevel.Information,
            exception: null,
            new MessageTemplateParser().Parse("Handled request"),
            [new LogEventProperty("CorrelationId", new ScalarValue(CorrelationId))]);

        using var writer = new StringWriter();
        new MessageTemplateTextFormatter(template).Format(logEvent, writer);

        Assert.Contains(CorrelationId, writer.ToString(), StringComparison.Ordinal);
    }

    private static string ReadConsoleTemplate()
    {
        using var document = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));

        var console = document.RootElement
            .GetProperty("Serilog")
            .GetProperty("WriteTo")
            .EnumerateArray()
            .Single(sink => sink.GetProperty("Name").GetString() == "Console");

        return console.GetProperty("Args").GetProperty("outputTemplate").GetString()
            ?? throw new InvalidOperationException("The console sink has no output template.");
    }

    private sealed class CapturingSink : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> events = new();

        public IReadOnlyCollection<LogEvent> Events => events;

        public void Emit(LogEvent logEvent) => events.Enqueue(logEvent);
    }
}
