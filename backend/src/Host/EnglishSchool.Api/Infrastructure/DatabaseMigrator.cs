using EnglishSchool.SharedKernel.Persistence;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>
/// Applies every module's EF Core migrations at startup when <c>Database:MigrateOnStartup</c> is true
/// (Development and integration tests). Production uses migration bundles from CI instead (Stage 1b).
/// Registered before other hosted services, so the schema exists before the outbox processor starts.
/// </summary>
internal sealed partial class DatabaseMigrator(
    IEnumerable<IModuleDatabase> databases,
    IConfiguration configuration,
    ILogger<DatabaseMigrator> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Database:MigrateOnStartup", defaultValue: false))
        {
            return;
        }

        foreach (var database in databases)
        {
            LogMigrating(logger, database.Name);
            await database.MigrateAsync(cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying migrations for {Database}")]
    private static partial void LogMigrating(ILogger logger, string database);
}
