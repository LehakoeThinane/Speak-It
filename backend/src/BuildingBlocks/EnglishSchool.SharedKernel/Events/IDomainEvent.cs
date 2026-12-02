namespace EnglishSchool.SharedKernel.Events;

/// <summary>Something that happened inside a module.</summary>
public interface IDomainEvent;

/// <summary>
/// An event other modules may subscribe to. Defined in a module's <c>.Contracts</c> project and delivered through
/// the outbox. Must carry IDs and facts only, never secrets.
/// </summary>
public interface IIntegrationEvent : IDomainEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredAt { get; }
}

/// <summary>Handles an integration event delivered by the outbox. Runs once per event per handler.</summary>
public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
}
