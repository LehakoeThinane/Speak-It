using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.Modules.Catalogue.Features.Browse;
using EnglishSchool.Modules.Catalogue.Features.Courses;
using EnglishSchool.Modules.Catalogue.Features.Versions;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.Modules.Catalogue.Infrastructure.Demo;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Modules;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.Modules.Catalogue;

/// <summary>Tracks, courses and their versioned content, authored by admins.</summary>
public sealed class CatalogueModule : IModule
{
    public string Name => CatalogueModuleDbContext.Schema;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddCatalogueModule(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api) => api.MapCatalogueEndpoints();
}

/// <summary>Settings under <c>Catalogue</c>.</summary>
public sealed class CatalogueModuleOptions
{
    public const string Section = "Catalogue";

    /// <summary>
    /// Four-eyes publishing (D5): when on, the admin who publishes must not be the one who submitted. Off until a
    /// second admin exists; the audit log records who did each step either way.
    /// </summary>
    public bool RequireSecondReviewer { get; set; }
}

public static class CatalogueModuleExtensions
{
    public static IServiceCollection AddCatalogueModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ?? string.Empty;

        services.AddOptions<CatalogueModuleOptions>()
            .Bind(configuration.GetSection(CatalogueModuleOptions.Section))
            .ValidateOnStart();

        services.AddDbContext<CatalogueModuleDbContext>((sp, options) =>
            options.UseCatalogueDatabase(connectionString).UseOutbox(sp));
        services.AddModuleDatabase<CatalogueModuleDbContext>();
        services.AddModuleOutbox<CatalogueModuleDbContext>();

        services.AddSingleton<MarkdownRenderer>();
        services.AddScoped<CourseHandler>();
        services.AddScoped<BrowseHandler>();
        services.AddHostedService<DemoCourseSeeder>(); // after the Host's migrator; no-op unless enabled
        services.AddScoped<VersionWriter>();
        services.AddScoped<ICatalogueModule, CatalogueModuleApi>();
        services.AddValidatorsFromAssemblyContaining<CatalogueModule>(includeInternalTypes: true);
        return services;
    }

    /// <summary>Authoring is for admins with a two-factor session; tutors can't author (Stage 2 plan, D1).</summary>
    public static IEndpointRouteBuilder MapCatalogueEndpoints(this IEndpointRouteBuilder api)
    {
        var catalogue = api.MapGroup("/catalogue")
            .WithTags("Catalogue")
            .RequireAuthorization(AuthPolicies.Admin)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        catalogue.MapCourseEndpoints();
        catalogue.MapVersionEndpoints();
        api.MapBrowseEndpoints();
        return api;
    }
}
