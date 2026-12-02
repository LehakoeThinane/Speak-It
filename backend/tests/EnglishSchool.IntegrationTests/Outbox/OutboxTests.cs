using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace EnglishSchool.IntegrationTests.Outbox;

/// <summary>
/// The outbox against real PostgreSQL: atomic writes, signalling after commit, delivery, retries with back-off,
/// per-handler idempotency and giving up. Each test gets its own service provider and clean tables.
/// </summary>
public sealed class OutboxTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly SemaphoreSlim SchemaLock = new(1, 1);

    private readonly MutableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
    private ServiceProvider _services = null!;

    private HandlerLog Log => _services.GetRequiredService<HandlerLog>();

    private OutboxSignal Signal => _services.GetRequiredService<OutboxSignal>();

    public async ValueTask InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Outbox:MaxAttempts"] = "3" })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(_clock);
        services.AddLogging();
        services.AddOutboxCore(configuration);
        services.AddDbContext<OutboxTestDbContext>((sp, o) => o.UseNpgsql(factory.ConnectionString).UseOutbox(sp));
        services.AddModuleOutbox<OutboxTestDbContext>();
        services.AddSingleton<HandlerLog>();
        services.AddIntegrationEventHandler<ThingCreated, RecordingHandler>();
        services.AddIntegrationEventHandler<ThingCreated, FlakyHandler>();
        _services = services.BuildServiceProvider(validateScopes: true);

        await SchemaLock.WaitAsync();
        try
        {
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>();
            await db.Database.ExecuteSqlRawAsync($"DROP SCHEMA IF EXISTS {OutboxTestDbContext.Schema} CASCADE");
            // EnsureCreated is a no-op once the database has any tables (the modules' migrations), so create ours directly.
            await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
        }
        catch
        {
            SchemaLock.Release();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        SchemaLock.Release();
    }

    [Fact]
    public async Task Saving_an_aggregate_writes_its_event_to_the_outbox_in_the_same_save()
    {
        var thing = await CreateThingAsync("first");

        var messages = await QueryAsync(db => db.Set<OutboxMessage>().ToListAsync());

        var message = messages.ShouldHaveSingleItem();
        message.Type.ShouldStartWith(typeof(ThingCreated).FullName!);
        message.Payload.ShouldContain(thing.Id.ToString());
        message.ProcessedAt.ShouldBeNull();
        message.NextAttemptAt.ShouldBe(_clock.GetUtcNow());
    }

    [Fact]
    public async Task Rolled_back_transaction_leaves_no_outbox_message()
    {
        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>();
            await using var transaction = await db.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            db.Things.Add(Thing.Create("rolled back", _clock.GetUtcNow()));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            await transaction.RollbackAsync(TestContext.Current.CancellationToken);
        }

        (await QueryAsync(db => db.Set<OutboxMessage>().CountAsync())).ShouldBe(0);
        (await QueryAsync(db => db.Things.CountAsync())).ShouldBe(0);
    }

    [Fact]
    public async Task Processor_is_signalled_after_save()
    {
        await DrainSignalAsync();

        await CreateThingAsync("signal me");

        (await Signal.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken)).ShouldBeTrue();
    }

    [Fact]
    public async Task Explicit_transaction_signals_only_on_commit()
    {
        await DrainSignalAsync();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        db.Things.Add(Thing.Create("in a transaction", _clock.GetUtcNow()));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        (await Signal.WaitAsync(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken)).ShouldBeFalse();

        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        (await Signal.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken)).ShouldBeTrue();
    }

    [Fact]
    public async Task Processor_delivers_to_every_handler_and_marks_the_message_processed()
    {
        var thing = await CreateThingAsync("deliver me");

        await RunProcessorAsync();

        Log.Calls.ShouldBe([(nameof(RecordingHandler), thing.Id), (nameof(FlakyHandler), thing.Id)], ignoreOrder: true);
        var message = (await QueryAsync(db => db.Set<OutboxMessage>().ToListAsync())).ShouldHaveSingleItem();
        message.ProcessedAt.ShouldBe(_clock.GetUtcNow());
        message.Attempts.ShouldBe(0);
        (await QueryAsync(db => db.Set<OutboxConsumer>().CountAsync())).ShouldBe(2);
    }

    [Fact]
    public async Task Processed_messages_are_not_delivered_again()
    {
        await CreateThingAsync("once");
        await RunProcessorAsync();
        Log.Calls.Clear();

        await RunProcessorAsync();

        Log.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Failing_subscriber_is_retried_with_backoff_and_others_are_not_repeated()
    {
        Log.FailuresLeft = 1;
        var thing = await CreateThingAsync("flaky");

        await RunProcessorAsync();

        // First attempt: RecordingHandler succeeded, FlakyHandler failed.
        Log.Calls.ShouldBe([(nameof(RecordingHandler), thing.Id)]);
        var failed = (await QueryAsync(db => db.Set<OutboxMessage>().ToListAsync())).ShouldHaveSingleItem();
        failed.ProcessedAt.ShouldBeNull();
        failed.Attempts.ShouldBe(1);
        failed.LastError.ShouldNotBeNull().ShouldContain("Simulated subscriber failure");
        failed.NextAttemptAt.ShouldBe(_clock.GetUtcNow() + TimeSpan.FromSeconds(2));

        // Not due yet: nothing happens.
        await RunProcessorAsync();
        Log.Calls.Count.ShouldBe(1);

        // Due: only the failed handler runs again.
        _clock.Advance(TimeSpan.FromSeconds(2));
        await RunProcessorAsync();

        Log.Calls.ShouldBe([(nameof(RecordingHandler), thing.Id), (nameof(FlakyHandler), thing.Id)]);
        var done = (await QueryAsync(db => db.Set<OutboxMessage>().ToListAsync())).ShouldHaveSingleItem();
        done.ProcessedAt.ShouldNotBeNull();
        done.LastError.ShouldBeNull();
    }

    [Fact]
    public async Task Message_is_left_for_an_operator_after_max_attempts()
    {
        Log.FailuresLeft = int.MaxValue;
        await CreateThingAsync("hopeless");

        for (var i = 0; i < 5; i++)
        {
            await RunProcessorAsync();
            _clock.Advance(TimeSpan.FromHours(1));
        }

        var message = (await QueryAsync(db => db.Set<OutboxMessage>().ToListAsync())).ShouldHaveSingleItem();
        message.Attempts.ShouldBe(3); // MaxAttempts in this test
        message.ProcessedAt.ShouldBeNull();
    }

    [Fact]
    public async Task A_message_leased_by_another_processor_is_skipped_until_the_lease_runs_out()
    {
        var thing = await CreateThingAsync("leased elsewhere");
        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>();
            await db.Set<OutboxMessage>().ExecuteUpdateAsync(
                s => s.SetProperty(m => m.LockedUntil, _clock.GetUtcNow().AddMinutes(1)),
                TestContext.Current.CancellationToken);
        }

        await RunProcessorAsync();
        Log.Calls.ShouldBeEmpty();

        // The other processor died: its lease expires and we take over.
        _clock.Advance(TimeSpan.FromMinutes(2));
        await RunProcessorAsync();

        Log.Calls.Count.ShouldBe(2);
        Log.Calls.ShouldAllBe(c => c.ThingId == thing.Id);
        var message = (await QueryAsync(db => db.Set<OutboxMessage>().ToListAsync())).ShouldHaveSingleItem();
        message.ProcessedAt.ShouldNotBeNull();
        message.LockedUntil.ShouldBeNull();
    }

    [Fact]
    public async Task No_transaction_is_held_open_while_handlers_run()
    {
        await CreateThingAsync("check locks");
        var handlerSawOpenTransaction = false;
        Log.DuringHandler = async () =>
        {
            // Another connection takes a lock that conflicts with any open outbox transaction. If the processor held one,
            // this would block until the timeout.
            await using var scope = _services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>();
            db.Database.SetCommandTimeout(TimeSpan.FromSeconds(3));
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                await db.Database.ExecuteSqlRawAsync(
                    $"LOCK TABLE {OutboxTestDbContext.Schema}.outbox_messages IN ACCESS EXCLUSIVE MODE NOWAIT");
            }
            catch (Npgsql.PostgresException)
            {
                handlerSawOpenTransaction = true;
            }

            await transaction.RollbackAsync();
        };

        await RunProcessorAsync();

        handlerSawOpenTransaction.ShouldBeFalse();
        Log.Calls.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Concurrent_processors_never_deliver_a_message_twice()
    {
        for (var i = 0; i < 30; i++)
        {
            await CreateThingAsync($"thing {i}");
        }

        var outbox = _services.GetServices<IModuleOutbox>().Single();
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            while (await outbox.ProcessBatchAsync(TestContext.Current.CancellationToken) > 0)
            {
            }
        })));

        Log.Calls.Count.ShouldBe(60); // 30 things x 2 handlers, no duplicates
        Log.Calls.Distinct().Count().ShouldBe(60);
    }

    private async Task<Thing> CreateThingAsync(string name)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>();
        var thing = Thing.Create(name, _clock.GetUtcNow());
        db.Things.Add(thing);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return thing;
    }

    private async Task<T> QueryAsync<T>(Func<OutboxTestDbContext, Task<T>> query)
    {
        await using var scope = _services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<OutboxTestDbContext>());
    }

    private Task RunProcessorAsync() =>
        _services.GetRequiredService<OutboxProcessor>().RunOnceAsync(TestContext.Current.CancellationToken);

    private async Task DrainSignalAsync()
    {
        while (await Signal.WaitAsync(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken))
        {
        }
    }
}
