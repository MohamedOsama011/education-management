using EducationManagement.API;
using EducationManagement.API.Health;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Observability;
using EducationManagement.Modules.AcademicManagement;
using EducationManagement.Modules.Attendance;
using EducationManagement.Modules.IdentityAccess;
using EducationManagement.Modules.PlatformOperations;
using EducationManagement.Modules.Scheduling;
using EducationManagement.Modules.StudentPayments;
using EducationManagement.Modules.TenantWorkspace;
using Npgsql;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    var connectionString = StartupConfiguration.GetValidatedConnectionString(builder.Configuration);

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

    builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

    builder.Services
        .AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>(
            "database",
            tags: [ReadinessEndpoint.ReadinessTag],
            timeout: DatabaseHealthCheck.ProbeTimeout);

    builder.Services.AddOpenApi();

    builder.Services
        .AddIdentityAccessModule(builder.Configuration)
        .AddTenantWorkspaceModule(builder.Configuration)
        .AddAcademicManagementModule(builder.Configuration)
        .AddSchedulingModule(builder.Configuration)
        .AddAttendanceModule(builder.Configuration)
        .AddStudentPaymentsModule(builder.Configuration)
        .AddPlatformOperationsModule(builder.Configuration);

    var app = builder.Build();

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseExceptionHandler();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi("/openapi/{documentName}.json");
    }

    var api = app.MapGroup("/api/v1");
    api.MapLiveness();
    api.MapReadiness();
    api.MapFallback((HttpContext context) =>
    {
        var problem = ApiProblemDetailsFactory.Create(
            context,
            StatusCodes.Status404NotFound,
            "RESOURCE_NOT_FOUND",
            "Resource not found",
            "The requested resource does not exist.");

        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return context.Response.WriteAsJsonAsync(problem);
    });

    app.Run();
}
catch (Exception exception) when (exception.GetType().Name != "StopTheHostException")
{
    Log.Fatal(exception, "Application terminated unexpectedly");
    Log.CloseAndFlush();
    return 1;
}

Log.CloseAndFlush();
return 0;

/// <summary>Exposed so integration tests can boot the real host.</summary>
public partial class Program;
