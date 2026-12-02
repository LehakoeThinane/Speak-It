using EnglishSchool.SharedKernel.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnglishSchool.SharedKernel.Outbox;

public static class OutboxServiceCollectionExtensions
{
    /// <summary>Host: shared outbox services and the background processor. Call once.</summary>
    public static IServiceCollection AddOutboxProcessor(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOutboxCore(configuration);
        services.AddHostedService<OutboxProcessor>();
        return services;
    }

    /// <summary>Shared outbox services without the hosted processor (also used by tests).</summary>
    public static IServiceCollection AddOutboxCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OutboxOptions>()
            .Bind(configuration.GetSection(OutboxOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<OutboxSignal>();
        services.TryAddSingleton<OutboxInterceptor>();
        services.TryAddSingleton<IntegrationEventDispatcherAccessor>();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<OutboxProcessor>();
        return services;
    }

    /// <summary>Module: delivers the outbox of <typeparamref name="TContext"/>.</summary>
    public static IServiceCollection AddModuleOutbox<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        services.AddSingleton<IModuleOutbox, ModuleOutbox<TContext>>();
        return services;
    }

    /// <summary>Module: subscribes <typeparamref name="THandler"/> to <typeparamref name="TEvent"/>.</summary>
    public static IServiceCollection AddIntegrationEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IIntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        services.AddScoped<IIntegrationEventHandler<TEvent>, THandler>();
        return services;
    }

    /// <summary>Module DbContext options: write raised integration events to the outbox.</summary>
    public static DbContextOptionsBuilder UseOutbox(this DbContextOptionsBuilder builder, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddInterceptors(services.GetRequiredService<OutboxInterceptor>());
    }
}
