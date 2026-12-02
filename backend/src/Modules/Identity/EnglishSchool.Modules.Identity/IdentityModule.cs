using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Modules;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnglishSchool.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public string Name => IdentityModuleDbContext.Schema;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddIdentityModule(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api) => api.MapIdentityEndpoints();
}

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ?? string.Empty;

        services.AddHttpContextAccessor();
        services.TryAddScoped<ICurrentAccount, ClaimsCurrentAccount>();

        services.AddDbContext<IdentityModuleDbContext>((sp, options) =>
            options.UseIdentityDatabase(connectionString).UseOutbox(sp));
        services.AddModuleDatabase<IdentityModuleDbContext>();
        services.AddModuleOutbox<IdentityModuleDbContext>();

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder api)
    {
        // Endpoints are added feature by feature (Stage 1a steps 8–10).
        return api;
    }
}
