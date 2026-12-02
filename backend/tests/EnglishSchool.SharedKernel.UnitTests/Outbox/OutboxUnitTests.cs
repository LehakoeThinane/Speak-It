using EnglishSchool.SharedKernel.Events;
using EnglishSchool.SharedKernel.Outbox;

namespace EnglishSchool.SharedKernel.UnitTests.Outbox;

public sealed class OutboxUnitTests
{
    public sealed record SampleEvent(Guid EventId, DateTimeOffset OccurredAt, string Name) : IIntegrationEvent;

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(5, 32)]
    [InlineData(9, 512)]
    [InlineData(10, 900)] // capped at 15 minutes
    [InlineData(50, 900)]
    public void Backoff_doubles_and_is_capped(int attempts, int expectedSeconds)
    {
        new OutboxOptions().BackoffFor(attempts).ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public async Task Signal_wakes_a_waiter()
    {
        var signal = new OutboxSignal();
        signal.Notify();

        (await signal.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBeTrue();
    }

    [Fact]
    public async Task Many_signals_collapse_into_one()
    {
        var signal = new OutboxSignal();
        signal.Notify();
        signal.Notify();
        signal.Notify();

        (await signal.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await signal.WaitAsync(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task Wait_times_out_without_a_signal()
    {
        var signal = new OutboxSignal();

        (await signal.WaitAsync(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public void Serializer_round_trips_an_event()
    {
        var original = new SampleEvent(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch, "hello");

        var restored = OutboxSerializer.Deserialize(
            OutboxSerializer.TypeName(typeof(SampleEvent)), OutboxSerializer.Serialize(original));

        restored.ShouldBe(original);
    }

    [Fact]
    public void Serializer_refuses_types_that_are_not_integration_events()
    {
        var ex = Should.Throw<InvalidOperationException>(() =>
            OutboxSerializer.Deserialize(OutboxSerializer.TypeName(typeof(System.IO.FileInfo)), "{}"));

        ex.Message.ShouldContain("not an integration event");
    }

    [Fact]
    public void Serializer_refuses_unknown_types()
    {
        Should.Throw<InvalidOperationException>(() => OutboxSerializer.Deserialize("No.Such.Type, Nowhere", "{}"));
    }
}
