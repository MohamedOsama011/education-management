using EducationManagement.API;
using EducationManagement.API.Account;
using EducationManagement.API.Auth;
using EducationManagement.API.Health;
using EducationManagement.API.OpenApi;
using EducationManagement.API.Security;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Observability;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.AcademicManagement;
using EducationManagement.Modules.Attendance;
using EducationManagement.Modules.IdentityAccess;
using EducationManagement.Modules.PlatformOperations;
using EducationManagement.Modules.Scheduling;
using EducationManagement.Modules.StudentPayments;
using EducationManagement.Modules.TenantWorkspace;
using FluentValidation;
using Npgsql;
using Scalar.AspNetCore;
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
    var authOptions = StartupConfiguration.GetValidatedAuthSecurityOptions(builder.Configuration, builder.Environment);

    builder.Services.AddSingleton(authOptions);
    builder.Services.AddSingleton<IPostgresTransactionCoordinator, PostgresTransactionCoordinator>();
    builder.Services.AddScoped<TenantContextResolver>();
    builder.Services.AddScoped<PublicRegistrationGate>();
    builder.Services.AddScoped<TeacherSignupOrchestrator>();
    builder.Services.AddScoped<global::FluentValidation.IValidator<EducationManagement.API.Auth.Requests.RegisterRequest>, EducationManagement.API.Auth.Validators.RegisterRequestValidator>();
    builder.Services.AddScoped<global::FluentValidation.IValidator<EducationManagement.API.Auth.Requests.LoginRequest>, EducationManagement.API.Auth.Validators.LoginRequestValidator>();
    builder.Services.AddScoped<global::FluentValidation.IValidator<EducationManagement.API.Auth.Requests.ChangePasswordRequest>, EducationManagement.API.Auth.Validators.ChangePasswordRequestValidator>();
    builder.Services.AddScoped<global::FluentValidation.IValidator<EducationManagement.API.Account.Requests.UpdateContactDetailsRequest>, EducationManagement.API.Auth.Validators.UpdateContactDetailsRequestValidator>();

    builder.Services.AddAuthJwtBearer(authOptions);
    builder.Services.AddAuthAntiforgery(authOptions);
    builder.Services.AddStrictCors(authOptions);
    builder.Services.AddAuthRateLimiting(authOptions);

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

    builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

    builder.Services
        .AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>(
            "database",
            tags: [ReadinessEndpoint.ReadinessTag],
            timeout: DatabaseHealthCheck.ProbeTimeout);

    builder.Services.AddOpenApi(options =>
        options.AddDocumentTransformer<AuthOpenApi.BearerSecurityDocumentTransformer>());
    builder.Services.AddAuthOpenApi();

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
    app.UseMiddleware<AuthNoStoreMiddleware>();
    app.ApplyTransportSecurity(app.Environment);
    app.UseSerilogRequestLogging();
    app.UseCors(CorsConfiguration.PolicyName);
    app.UseAuthentication();
    app.UseMiddleware<TenantContextMiddleware>();
    app.UseRateLimiter();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi("/openapi/{documentName}.json");
        app.MapScalarApiReference();
    }

    var api = app.MapGroup("/api/v1");
    api.MapLiveness();
    api.MapReadiness();
    app.MapAuthEndpoints();
    app.MapAccountEndpoints();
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
