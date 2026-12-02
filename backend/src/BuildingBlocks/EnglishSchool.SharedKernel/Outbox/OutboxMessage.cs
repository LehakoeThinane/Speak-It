namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>An integration event waiting to be delivered. Each module keeps these in its own schema.</summary>
public sealed class OutboxMessage
{
    public Guid Id { get; init; }

    /// <summary>Event type as "Full.Type.Name, AssemblyName" (no version), used to deserialise the payload.</summary>
    public required string Type { get; init; }

    /// <summary>The event as JSON.</summary>
    public required string Payload { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public int Attempts { get; set; }

    public string? LastError { get; set; }

    /// <summary>Not delivered before this time (back-off after a failure).</summary>
    public DateTimeOffset NextAttemptAt { get; set; }

    /// <summary>
    /// Set while a processor is delivering the message, so other instances skip it. If that processor dies, the
    /// lease simply runs out and the message is picked up again.
    /// </summary>
    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>
    /// Wraps an event that has no aggregate to raise it (for example "someone tried to register with an existing
    /// email"). Add it to the module's DbContext so it commits with the rest of the unit of work.
    /// </summary>
    public static OutboxMessage From(Events.IIntegrationEvent integrationEvent, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);
        return new OutboxMessage
        {
            Id = integrationEvent.EventId,
            Type = OutboxSerializer.TypeName(integrationEvent.GetType()),
            Payload = OutboxSerializer.Serialize(integrationEvent),
            OccurredAt = integrationEvent.OccurredAt,
            NextAttemptAt = now,
        };
    }
}

/// <summary>Records that one handler has processed one message, so a retry skips it.</summary>
public sealed class OutboxConsumer
{
    public Guid MessageId { get; init; }

    public required string HandlerName { get; init; }

    public DateTimeOffset ProcessedAt { get; init; }
}
