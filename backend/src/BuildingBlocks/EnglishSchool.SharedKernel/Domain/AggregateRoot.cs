using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.SharedKernel.Domain;

/// <summary>
/// Root of a consistency boundary. Raises domain events; any that are <see cref="IIntegrationEvent"/>s are written to
/// the module's outbox in the same <c>SaveChanges</c> (see ADR 0006).
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(Guid id)
        : base(id)
    {
    }

    /// <summary>For EF Core materialisation only.</summary>
    protected AggregateRoot()
    {
    }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
