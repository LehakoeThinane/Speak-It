using EnglishSchool.Modules.Enrolment.Domain;

namespace EnglishSchool.Modules.Enrolment.UnitTests;

public sealed class ItemAccessTests
{
    private static readonly DateTimeOffset Start = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<Guid> None = [];

    private static OutlineItem Item(int position, string unlock = "Always", int? days = null, bool preview = false, int? due = null) =>
        new(Guid.CreateVersion7(), position, preview, unlock, days, due);

    private static ItemAccessState One(Domain.Enrolment? enrolment, OutlineItem item, DateTimeOffset now) =>
        ItemAccess.Evaluate(enrolment, [item], None, now).ShouldHaveSingleItem();

    [Fact]
    public void Without_an_enrolment_only_free_previews_open()
    {
        var preview = Item(1, preview: true);
        var locked = Item(2);

        var states = ItemAccess.Evaluate(null, [preview, locked], None, Start);

        states[0].Kind.ShouldBe(AccessKind.Preview);
        states[0].CanOpen.ShouldBeTrue();
        states[1].Kind.ShouldBe(AccessKind.Locked);
        states[1].Reason.ShouldBe(LockReason.NotEnrolled);
        states[1].DueAt.ShouldBeNull();
    }

    [Fact]
    public void An_enrolled_learner_opens_an_always_item()
    {
        var state = One(EnrolmentTests.NewTrial(Start), Item(1), Start.AddHours(1));

        state.Kind.ShouldBe(AccessKind.Open);
        state.Reason.ShouldBe(LockReason.None);
    }

    [Fact]
    public void Everything_but_previews_locks_when_access_ends()
    {
        var enrolment = EnrolmentTests.NewTrial(Start);
        var after = Start.AddDays(15);

        var states = ItemAccess.Evaluate(enrolment, [Item(1, preview: true), Item(2)], None, after);

        states[0].Kind.ShouldBe(AccessKind.Preview);
        states[1].Reason.ShouldBe(LockReason.AccessEnded);
    }

    [Fact]
    public void After_previous_waits_for_the_previous_item()
    {
        var enrolment = EnrolmentTests.NewTrial(Start);
        var first = Item(1);
        var second = Item(2, "AfterPrevious");

        var before = ItemAccess.Evaluate(enrolment, [first, second], None, Start);
        var afterDone = ItemAccess.Evaluate(enrolment, [first, second], new HashSet<Guid> { first.Id }, Start);

        before[1].Reason.ShouldBe(LockReason.PreviousNotCompleted);
        afterDone[1].Kind.ShouldBe(AccessKind.Open);
    }

    [Fact]
    public void After_previous_on_the_first_item_is_open()
    {
        One(EnrolmentTests.NewTrial(Start), Item(1, "AfterPrevious"), Start).Kind.ShouldBe(AccessKind.Open);
    }

    [Fact]
    public void Order_comes_from_position_not_list_order()
    {
        var enrolment = EnrolmentTests.NewTrial(Start);
        var first = Item(1);
        var second = Item(2, "AfterPrevious");

        var states = ItemAccess.Evaluate(enrolment, [second, first], new HashSet<Guid> { first.Id }, Start);

        states.Select(s => s.ItemId).ShouldBe([first.Id, second.Id]);
        states[1].Kind.ShouldBe(AccessKind.Open);
    }

    [Fact]
    public void After_days_opens_on_the_day()
    {
        var enrolment = EnrolmentTests.NewTrial(Start);
        var item = Item(1, "AfterDays", days: 3);

        var early = One(enrolment, item, Start.AddDays(3).AddSeconds(-1));
        var onTime = One(enrolment, item, Start.AddDays(3));

        early.Reason.ShouldBe(LockReason.NotYet);
        early.OpensAt.ShouldBe(Start.AddDays(3));
        onTime.Kind.ShouldBe(AccessKind.Open);
    }

    [Fact]
    public void Free_previews_ignore_unlock_rules()
    {
        One(EnrolmentTests.NewTrial(Start), Item(1, "AfterDays", days: 5, preview: true), Start).Kind.ShouldBe(AccessKind.Preview);
    }

    [Fact]
    public void Due_dates_are_suggestions_and_never_lock()
    {
        var state = One(EnrolmentTests.NewTrial(Start), Item(1, due: 2), Start.AddDays(10));

        state.DueAt.ShouldBe(Start.AddDays(2));
        state.Kind.ShouldBe(AccessKind.Open);
    }
}
