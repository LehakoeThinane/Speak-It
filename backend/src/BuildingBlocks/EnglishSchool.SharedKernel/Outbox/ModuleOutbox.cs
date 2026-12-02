using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>One module's outbox, as seen by the processor.</summary>
public interface IModuleOutbox
{
    string Name { get; }

    /// <summary>Delivers up to one batch of due messages. Returns how many were claimed.</summary>
    Task<int> ProcessBatchAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Delivers the outbox of the module that owns <typeparamref name="TContext"/>.
/// <para>
/// A batch is claimed with a single statement that sets a short lease (<c>locked_until</c>) on rows picked with
/// <c>FOR UPDATE SKIP LOCKED</c>, so two instances never take the same message. Handlers then run <b>outside any
/// transaction</b>: holding a transaction open while handlers use other connections can deadlock against anything that
/// needs a strong table lock (a migration, for example), and the database cannot detect it.
/// </para>
/// <para>
/// Each successful handler's <see cref="OutboxConsumer"/> row is saved straight away, so a retry runs only the handlers
/// that failed. Delivery is at least once per handler; handlers must be idempotent (ADR 0006).
/// </para>
/// </summary>
public sealed partial class ModuleOutbox<TContext>(
    IServiceScopeFactory scopeFactory,
    IntegrationEventDispatcherAccessor dispatcherAccessor,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<ModuleOutbox<TContext>> logger) : IModuleOutbox
    where TContext : DbContext
{
    public string Name => typeof(TContext).Name;

    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var dispatcher = dispatcherAccessor.Dispatcher;

        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();

        var now = timeProvider.GetUtcNow();
        var messages = await context.Set<OutboxMessage>()
            .FromSqlRaw(ClaimSql(context), now, settings.MaxAttempts, settings.BatchSize, now + settings.LeaseDuration)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            return 0;
        }

        var ids = messages.Select(m => m.Id).ToList();
        var done = (await context.Set<OutboxConsumer>()
                .AsNoTracking()
                .Where(c => ids.Contains(c.MessageId))
                .Select(c => new { c.MessageId, c.HandlerName })
                .ToListAsync(cancellationToken))
            .ToLookup(c => c.MessageId, c => c.HandlerName);

        foreach (var message in messages.OrderBy(m => m.OccurredAt))
        {
            await DeliverAsync(context, dispatcher, message, done[message.Id].ToHashSet(StringComparer.Ordinal), settings, cancellationToken);
        }

        return messages.Count;
    }

    private async Task DeliverAsync(
        TContext context,
        IntegrationEventDispatcher dispatcher,
        OutboxMessage message,
        HashSet<string> alreadyHandled,
        OutboxOptions settings,
        CancellationToken cancellationToken)
    {
        Exception? failure = null;

        try
        {
            var integrationEvent = OutboxSerializer.Deserialize(message.Type, message.Payload);
            var handlers = dispatcher.HandlerNamesFor(integrationEvent.GetType());

            foreach (var handlerName in handlers.Where(h => !alreadyHandled.Contains(h)))
            {
                try
                {
                    await dispatcher.InvokeAsync(integrationEvent, handlerName, cancellationToken);
                }
#pragma warning disable CA1031 // One failing handler must not stop the others or the batch.
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
                {
                    failure ??= ex;
                    LogHandlerFailed(logger, ex, handlerName, message.Id, message.Attempts + 1);
                    continue;
                }

                // Record success at once, so a crash later in the batch doesn't make this handler run again.
                context.Set<OutboxConsumer>().Add(new OutboxConsumer
                {
                    MessageId = message.Id,
                    HandlerName = handlerName,
                    ProcessedAt = timeProvider.GetUtcNow(),
                });
                await context.SaveChangesAsync(cancellationToken);
            }
        }
#pragma warning disable CA1031 // A message that can't be read is recorded as failed, not thrown.
        catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
#pragma warning restore CA1031
        {
            failure = ex;
            LogUnreadable(logger, ex, message.Id, message.Type);
        }

        var now = timeProvider.GetUtcNow();
        message.LockedUntil = null;

        if (failure is null)
        {
            message.ProcessedAt = now;
            message.LastError = null;
        }
        else
        {
            message.Attempts++;
            message.LastError = Truncate($"{failure.GetType().Name}: {failure.Message}", 4000);
            message.NextAttemptAt = now + settings.BackoffFor(message.Attempts);

            if (message.Attempts >= settings.MaxAttempts)
            {
                LogGaveUp(logger, message.Id, message.Type, message.Attempts);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static string ClaimSql(DbContext context)
    {
        var entity = context.Model.FindEntityType(typeof(OutboxMessage))
            ?? throw new InvalidOperationException($"{typeof(TContext).Name} does not map the outbox. Call modelBuilder.AddOutbox().");
        var table = entity.GetSchema() is { } schema
            ? $"\"{schema}\".\"{entity.GetTableName()}\""
            : $"\"{entity.GetTableName()}\"";

        // One statement, so it commits on its own: {0} now, {1} max attempts, {2} batch size, {3} lease end.
        // Parameters are sent as real parameters; only the table name (from the EF model) is formatted in.
        return $$"""
            UPDATE {{table}} SET locked_until = {3}
            WHERE id IN (
                SELECT id FROM {{table}}
                WHERE processed_at IS NULL
                  AND next_attempt_at <= {0}
                  AND attempts < {1}
                  AND (locked_until IS NULL OR locked_until < {0})
                ORDER BY occurred_at
                LIMIT {2}
                FOR UPDATE SKIP LOCKED)
            RETURNING *
            """;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox handler {Handler} failed for message {MessageId} (attempt {Attempt})")]
    private static partial void LogHandlerFailed(ILogger logger, Exception exception, string handler, Guid messageId, int attempt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox message {MessageId} of type {Type} could not be read")]
    private static partial void LogUnreadable(ILogger logger, Exception exception, Guid messageId, string type);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox message {MessageId} of type {Type} gave up after {Attempts} attempts")]
    private static partial void LogGaveUp(ILogger logger, Guid messageId, string type, int attempts);
}

/// <summary>Lets <see cref="ModuleOutbox{TContext}"/> (public) depend on the internal dispatcher.</summary>
public sealed class IntegrationEventDispatcherAccessor(IServiceScopeFactory scopeFactory)
{
    internal IntegrationEventDispatcher Dispatcher { get; } = new(scopeFactory);
}
