using EnglishSchool.Modules.Media.Contracts;
using EnglishSchool.Modules.Media.Features;
using EnglishSchool.Modules.Media.Infrastructure;
using EnglishSchool.SharedKernel.Modules;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Media;

/// <summary>Video records, direct uploads to the video host and encoding status from its webhooks (D8).</summary>
public sealed class MediaModule : IModule
{
    public string Name => MediaModuleDbContext.Schema;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddMediaModule(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var media = api.MapGroup("/media").WithTags("Media")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        media.MapVideoEndpoints();
        if (!api.ServiceProvider.GetRequiredService<IOptions<MediaOptions>>().Value.UsesBunny)
        {
            media.MapLocalUploadEndpoints();
        }
    }
}

public static class MediaModuleExtensions
{
    public static IServiceCollection AddMediaModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ?? string.Empty;
        var section = configuration.GetSection(MediaOptions.Section);

        services.AddOptions<MediaOptions>().Bind(section).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<MediaOptions>, MediaEnvironmentCheck>();

        services.AddDbContext<MediaModuleDbContext>((sp, options) =>
            options.UseMediaDatabase(connectionString).UseOutbox(sp));
        services.AddModuleDatabase<MediaModuleDbContext>();
        services.AddModuleOutbox<MediaModuleDbContext>();

        var options = section.Get<MediaOptions>() ?? new MediaOptions();
        if (options.UsesBunny)
        {
            services.AddHttpClient<IVideoHost, BunnyVideoHost>(c => c.BaseAddress = options.Bunny.ApiBaseUrl)
                .AddStandardResilienceHandler();
        }
        else
        {
            services.AddSingleton<IVideoHost, LocalVideoHost>();
        }

        services.AddSingleton<IWebhookReader, BunnyWebhookReader>();
        services.AddSingleton<IWebhookReader, LocalWebhookReader>();
        services.AddScoped<WebhookInbox>();
        services.AddScoped<WebhookProcessor>();
        services.AddScoped<WebhookSweep>();
        services.AddHostedService<MediaRecurringJobs>();
        services.AddScoped<IMediaModule, MediaModuleApi>();
        services.AddValidatorsFromAssemblyContaining<MediaModule>(includeInternalTypes: true);
        return services;
    }
}
