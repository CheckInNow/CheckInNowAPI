using System.Security.Claims;
using System.Threading.RateLimiting;
using Api.Endpoints;
using Api.Extensions;
using Application;
using Infrastructure;
using Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using ServiceDefaults;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Aspire service defaults (OpenTelemetry, health checks, service discovery)
    builder.AddServiceDefaults();

    // Serilog
    builder.Host.UseSerilog((context, loggerConfiguration) =>
        loggerConfiguration.ReadFrom.Configuration(context.Configuration),
        writeToProviders: true);

    // Aspire-managed PostgreSQL
    builder.AddNpgsqlDbContext<AppDbContext>("db");

    // Aspire-managed Redis (HybridCache L2), optional: without it HybridCache uses only the in-memory cache
    if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("cache")))
    {
        builder.AddRedisDistributedCache("cache");
    }

    // Application & Infrastructure
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // Global exception handling
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // OpenAPI with JWT Bearer security scheme
    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            var info = document.Info ?? new Microsoft.OpenApi.OpenApiInfo();
            info.Title = "CheckInNow API";
            info.Version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            document.Info = info;

            var components = document.Components ?? new Microsoft.OpenApi.OpenApiComponents();
            components.SecuritySchemes ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiSecurityScheme>();
            components.SecuritySchemes["Bearer"] = new Microsoft.OpenApi.OpenApiSecurityScheme
            {
                Type = Microsoft.OpenApi.SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your JWT token"
            };

            document.Components = components;

            var schemeReference = new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer");
            var securityRequirement = new Microsoft.OpenApi.OpenApiSecurityRequirement
            {
                [schemeReference] = new List<string>()
            };

            document.Security ??= [];
            document.Security.Add(securityRequirement);
            return Task.CompletedTask;
        });
    });

    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
        .WithOrigins(builder.Configuration["Cors:Origin"] ?? "http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));


    // Rate limiting
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(RateLimitPolicies.ResendVerification, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 3,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0
                }));
        options.AddPolicy(RateLimitPolicies.ForgotPassword, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 3,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0
                }));
        options.AddPolicy(RateLimitPolicies.ResetPassword, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0
                }));
        options.AddPolicy(RateLimitPolicies.ChangePassword, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0
                }));
    });

    // ProblemDetails
    builder.Services.AddProblemDetails();

    var app = builder.Build();

    // Request logging must wrap the exception handler to log the real status code (e.g. 400 for validation errors)
    app.UseSerilogRequestLogging(options =>
    {
        options.GetLevel = (httpContext, _, exception) =>
        {
            if (exception is not null || httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError)
            {
                return LogEventLevel.Error;
            }

            if (httpContext.Request.Path.StartsWithSegments("/api/admin/logs"))
            {
                return LogEventLevel.Debug;
            }

            return LogEventLevel.Information;
        };
    });

    // Global exception handler
    app.UseExceptionHandler();
    app.UseCors();
    app.UseStatusCodePages();

    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Scalar:Enabled"))
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.WithTheme(ScalarTheme.Alternate);
            options.WithDefaultHttpClient(ScalarTarget.Shell, ScalarClient.Curl);
        });
    }

    app.UseAuthentication();
    app.UseAuthorization();

    app.UseRateLimiter();

    // Map endpoints
    app.MapIdentityEndpoints();
    app.MapConferenceEndpoints();
    app.MapRoomEndpoints();
    app.MapRegistrationEndpoints();
    app.MapSpeakerEndpoints();
    app.MapSessionEndpoints();
    app.MapAdminUserEndpoints();
    app.MapAdminLogEndpoints();
    app.MapCheckInEndpoints();
    app.MapDoorStaffEndpoints();
    app.MapConferencePlanEndpoints();
    app.MapSessionRatingEndpoints();

    // Aspire default endpoints (health, alive)
    app.MapDefaultEndpoints();

    // Apply migrations in development (in production they run in the deploy workflow)
    if (app.Environment.IsDevelopment())
    {
        await AppDbSeeder.MigrateAsync(app.Services);
    }

    // Roles and admin account from configuration (all environments)
    await IdentityInitializer.InitializeAsync(app.Services);

    // Seed sample data in development
    if (app.Environment.IsDevelopment())
    {
        await AppDbSeeder.SeedAsync(app.Services);
    }

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program;
