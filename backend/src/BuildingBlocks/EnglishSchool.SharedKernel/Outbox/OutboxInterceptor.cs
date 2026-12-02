using System.Data.Common;
using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>
/// Writes integration events raised by tracked aggregates into the outbox, inside the same <c>SaveChanges</c> (and so
/// the same transaction) as the change. Signals the processor only once the data is committed: straight after
/// <c>SaveChanges</c> when it ran its own transaction, or when an explicit transaction commits.
/// </summary>
public sealed class OutboxInterceptor(OutboxSignal signal, TimeProvider timeProvider)
    : SaveChangesInterceptor, IDbTransactionInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        WriteOutboxMessages(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        WriteOutboxMessages(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        SignalIfCommitted(eventData.Context);
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        SignalIfCommitted(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) => signal.Notify();

    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        signal.Notify();
        return Task.CompletedTask;
    }

    private void WriteOutboxMessages(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var aggregates = context.ChangeTracker.Entries<AggregateRoot>()
            .Select(e => e.Entity)
            .Where(a => a.DomainEvents.Count > 0)
            .ToList();

        var now = timeProvider.GetUtcNow();
        foreach (var aggregate in aggregates)
        {
            foreach (var integrationEvent in aggregate.DomainEvents.OfType<IIntegrationEvent>())
            {
                context.Set<OutboxMessage>().Add(new OutboxMessage
                {
                    Id = integrationEvent.EventId,
                    Type = OutboxSerializer.TypeName(integrationEvent.GetType()),
                    Payload = OutboxSerializer.Serialize(integrationEvent),
                    OccurredAt = integrationEvent.OccurredAt,
                    NextAttemptAt = now,
                });
            }

            aggregate.ClearDomainEvents();
        }
    }

    private void SignalIfCommitted(DbContext? context)
    {
        // Inside an explicit transaction the rows aren't visible yet; TransactionCommitted signals instead.
        if (context?.Database.CurrentTransaction is null)
        {
            signal.Notify();
        }
    }
}
