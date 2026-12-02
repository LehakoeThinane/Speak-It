using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.SharedKernel.UnitTests.Domain;

public sealed class AggregateRootTests
{
    private sealed record SomethingHappened(Guid EventId, DateTimeOffset OccurredAt) : IIntegrationEvent;

    private sealed class Thing : AggregateRoot
    {
        public Thing()
            : base(NewId())
        {
        }

        public void DoSomething() => Raise(new SomethingHappened(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void New_entity_gets_a_version_7_id()
    {
        new Thing().Id.Version.ShouldBe(7);
    }

    [Fact]
    public void Raised_events_are_collected_and_can_be_cleared()
    {
        var thing = new Thing();

        thing.DoSomething();
        thing.DoSomething();

        thing.DomainEvents.Count.ShouldBe(2);
        thing.DomainEvents.ShouldAllBe(e => e is IIntegrationEvent);

        thing.ClearDomainEvents();
        thing.DomainEvents.ShouldBeEmpty();
    }
}
