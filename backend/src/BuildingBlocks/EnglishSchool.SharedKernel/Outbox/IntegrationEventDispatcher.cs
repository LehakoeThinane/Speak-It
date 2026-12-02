using System.Collections.Concurrent;
using System.Reflection;
using EnglishSchool.SharedKernel.Events;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>Finds and invokes the in-process handlers for an integration event.</summary>
internal sealed class IntegrationEventDispatcher(IServiceScopeFactory scopeFactory)
{
    private static readonly ConcurrentDictionary<Type, Type> HandlerInterfaces = new();
    private static readonly MethodInfo InvokeMethod =
        typeof(IntegrationEventDispatcher).GetMethod(nameof(InvokeTyped), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>Names of every handler registered for <paramref name="eventType"/>.</summary>
    public IReadOnlyList<string> HandlerNamesFor(Type eventType)
    {
        using var scope = scopeFactory.CreateScope();
        return scope.ServiceProvider.GetServices(HandlerInterface(eventType))
            .Select(h => HandlerName(h!.GetType()))
            .ToList();
    }

    /// <summary>Runs one handler, in its own DI scope.</summary>
    public async Task InvokeAsync(IIntegrationEvent integrationEvent, string handlerName, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var eventType = integrationEvent.GetType();

        var handler = scope.ServiceProvider.GetServices(HandlerInterface(eventType))
            .FirstOrDefault(h => HandlerName(h!.GetType()) == handlerName)
            ?? throw new InvalidOperationException($"Handler '{handlerName}' is no longer registered.");

        // DoNotWrapExceptions: a handler that throws synchronously surfaces its own exception, not TargetInvocationException.
        var task = (Task)InvokeMethod.MakeGenericMethod(eventType)
            .Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, [handler, integrationEvent, cancellationToken], culture: null)!;
        await task;
    }

    internal static string HandlerName(Type handlerType) => handlerType.FullName ?? handlerType.Name;

    private static Type HandlerInterface(Type eventType) =>
        HandlerInterfaces.GetOrAdd(eventType, t => typeof(IIntegrationEventHandler<>).MakeGenericType(t));

    private static Task InvokeTyped<TEvent>(object handler, IIntegrationEvent integrationEvent, CancellationToken ct)
        where TEvent : IIntegrationEvent =>
        ((IIntegrationEventHandler<TEvent>)handler).HandleAsync((TEvent)integrationEvent, ct);
}
