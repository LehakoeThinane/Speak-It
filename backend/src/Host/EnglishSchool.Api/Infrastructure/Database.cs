using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>Bound from <c>ConnectionStrings</c>. The value comes from user-secrets locally and Key Vault in Azure.</summary>
internal sealed class DatabaseOptions
{
    public const string Section = "ConnectionStrings";

    [Required(ErrorMessage = "ConnectionStrings:Database is required. Set it with dotnet user-secrets (see README).")]
    public string Database { get; set; } = string.Empty;
}

internal static class Database
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(sp =>
            NpgsqlDataSource.Create(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Database));

        return services;
    }

    /// <summary>Reads the connection string at startup (for services configured before the container is built).</summary>
    public static string ConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString("Database") ?? string.Empty;
}
