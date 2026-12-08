using System.ComponentModel.DataAnnotations;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.SharedKernel.Modules;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.Modules.Catalogue;

/// <summary>Tracks, courses and their versioned content. Authoring endpoints arrive in Stage 2 Step 4.</summary>
public sealed class CatalogueModule : IModule
{
    public string Name => CatalogueModuleDbContext.Schema;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddCatalogueModule(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // Authoring endpoints arrive in Step 4.
    }
}

/// <summary>Settings under <c>Catalogue</c>.</summary>
public sealed class CatalogueModuleOptions
{
    public const string Section = "Catalogue";

    /// <summary>
    /// Four-eyes publishing (D5): when on, the admin who publishes must not be the one who submitted. Off until a
    /// second admin exists; the audit log records who did each step either way.
    /// </summary>
    [Required]
    public bool RequireSecondReviewer { get; set; }
}

public static class CatalogueModuleExtensions
{
    public static IServiceCollection AddCatalogueModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ?? string.Empty;

        services.AddOptions<CatalogueModuleOptions>()
            .Bind(configuration.GetSection(CatalogueModuleOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<CatalogueModuleDbContext>((sp, options) =>
            options.UseCatalogueDatabase(connectionString).UseOutbox(sp));
        services.AddModuleDatabase<CatalogueModuleDbContext>();
        services.AddModuleOutbox<CatalogueModuleDbContext>();
        return services;
    }
}
