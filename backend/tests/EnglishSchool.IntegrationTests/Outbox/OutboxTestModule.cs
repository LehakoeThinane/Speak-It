using System.Collections.Concurrent;
using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Events;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.IntegrationTests.Outbox;

// A tiny stand-in module with its own schema, so the outbox is tested without depending on a real module.

public sealed record ThingCreated(Guid EventId, DateTimeOffset OccurredAt, Guid ThingId, string Name) : IIntegrationEvent;

public sealed class Thing : AggregateRoot
{
    private Thing()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public static Thing Create(string name, DateTimeOffset now)
    {
        var thing = new Thing { Id = NewId(), Name = name };
        thing.Raise(new ThingCreated(Guid.CreateVersion7(), now, thing.Id, name));
        return thing;
    }
}

public sealed class OutboxTestDbContext(DbContextOptions<OutboxTestDbContext> options) : DbContext(options)
{
    public const string Schema = "outbox_test";

    public DbSet<Thing> Things => Set<Thing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Thing>(b =>
        {
            b.ToTable("things");
            b.HasKey(t => t.Id);
            b.Property(t => t.Name).HasMaxLength(100);
            b.Ignore(t => t.DomainEvents);
        });
        modelBuilder.AddOutbox();
    }
}

/// <summary>Records every event it sees. Shared across scopes so tests can inspect it.</summary>
public sealed class HandlerLog
{
    public ConcurrentQueue<(string Handler, Guid ThingId)> Calls { get; } = new();

    public int FailuresLeft { get; set; }

    /// <summary>Optional work the recording handler does while it runs (to probe database locks).</summary>
    public Func<Task>? DuringHandler { get; set; }
}

public sealed class RecordingHandler(HandlerLog log) : IIntegrationEventHandler<ThingCreated>
{
    public async Task HandleAsync(ThingCreated integrationEvent, CancellationToken cancellationToken)
    {
        if (log.DuringHandler is { } probe)
        {
            await probe();
        }

        log.Calls.Enqueue((nameof(RecordingHandler), integrationEvent.ThingId));
    }
}

public sealed class FlakyHandler(HandlerLog log) : IIntegrationEventHandler<ThingCreated>
{
    public Task HandleAsync(ThingCreated integrationEvent, CancellationToken cancellationToken)
    {
        if (log.FailuresLeft > 0)
        {
            log.FailuresLeft--;
            throw new InvalidOperationException("Simulated subscriber failure");
        }

        log.Calls.Enqueue((nameof(FlakyHandler), integrationEvent.ThingId));
        return Task.CompletedTask;
    }
}
