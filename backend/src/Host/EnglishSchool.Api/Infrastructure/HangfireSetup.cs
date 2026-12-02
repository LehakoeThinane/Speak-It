using Hangfire;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;

namespace EnglishSchool.Api.Infrastructure;

internal static class HangfireSetup
{
    /// <summary>
    /// Hangfire with PostgreSQL storage in the <c>hangfire</c> schema, for scheduled and retried jobs (not the outbox,
    /// see ADR 0006). The job server can be switched off with <c>Hangfire:ServerEnabled=false</c> (integration tests).
    /// </summary>
    public static IServiceCollection AddHostHangfire(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = Database.ConnectionString(configuration);

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(
                options => options.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions { SchemaName = "hangfire", PrepareSchemaIfNecessary = true }));

        if (configuration.GetValue("Hangfire:ServerEnabled", defaultValue: true))
        {
            services.AddHangfireServer();
        }

        return services;
    }

    /// <summary>Dashboard at <c>/hangfire</c>. Mapped in Development only, so it is open to the local developer.</summary>
    public static IEndpointRouteBuilder MapHostHangfireDashboard(this IEndpointRouteBuilder app)
    {
        app.MapHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = [new DevelopmentOnlyDashboardAuthorization()],
        });
        return app;
    }

    private sealed class DevelopmentOnlyDashboardAuthorization : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) =>
            context.GetHttpContext().RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
    }
}
