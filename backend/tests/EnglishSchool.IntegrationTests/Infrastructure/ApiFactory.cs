using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(EnglishSchool.IntegrationTests.Infrastructure.ApiFactory))]

namespace EnglishSchool.IntegrationTests.Infrastructure;

/// <summary>
/// One real PostgreSQL 17 container and one API host for the whole test run. Tests that need a changed host
/// (for example a replaced service) use <c>WithWebHostBuilder</c>, which shares the same database.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _database.GetConnectionString();

    public async ValueTask InitializeAsync() => await _database.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        builder.UseSetting("Hangfire:ServerEnabled", "false");
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }
}
