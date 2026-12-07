using EnglishSchool.SharedKernel.Outbox;
using Scalar.AspNetCore;
using Serilog;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>Wires up everything the Host provides to all modules.</summary>
internal static class HostSetup
{
    public static WebApplicationBuilder AddHostServices(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var configuration = builder.Configuration;

        services.AddSingleton(TimeProvider.System);

        builder.AddLogging();
        builder.AddTelemetry();
        services.AddDatabase(configuration);
        services.AddHostedService<DatabaseMigrator>(); // before the outbox processor and Hangfire
        services.AddHostProblemDetails();
        services.AddExceptionHandler<BadRequestExceptionHandler>();
        // Same behaviour in every environment: unreadable requests become exceptions handled above.
        services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
        services.AddHostForwardedHeaders(configuration);
        services.AddHostRateLimiting(configuration);
        services.AddHostAntiforgery();
        services.AddHostHealthChecks();
        services.AddHostHangfire(configuration);
        services.AddOutboxProcessor(configuration);

        services.AddAuthentication();
        services.AddAuthorization();
        services.AddOpenApi();

        return builder;
    }

    public static WebApplication UseHostPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseSerilogRequestLogging(o => o.GetLevel = RequestLogLevel.For);
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseMiddleware<SecurityHeadersMiddleware>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseSpaStaticFiles();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }

    public static WebApplication MapHostEndpoints(this WebApplication app)
    {
        app.MapHostHealthChecks();
        app.MapOpenApi();

        if (app.Environment.IsDevelopment())
        {
            app.MapScalarApiReference();
            app.MapHostHangfireDashboard();
        }

        app.MapSpaFallback();
        return app;
    }
}
