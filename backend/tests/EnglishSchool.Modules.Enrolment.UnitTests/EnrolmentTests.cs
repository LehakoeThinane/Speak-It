using EnglishSchool.Modules.Enrolment.Contracts;
using EnglishSchool.Modules.Enrolment.Domain;

namespace EnglishSchool.Modules.Enrolment.UnitTests;

public sealed class EnrolmentTests
{
    private static readonly DateTimeOffset Start = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Trial = TimeSpan.FromDays(14);

    internal static Domain.Enrolment NewTrial(DateTimeOffset? at = null) => Domain.Enrolment.StartTrial(
        Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
        Guid.CreateVersion7(), Guid.CreateVersion7(), at ?? Start, Trial);

    [Fact]
    public void Starting_a_trial_sets_the_window_and_raises_TrialStarted()
    {
        var enrolment = NewTrial();

        enrolment.Status.ShouldBe(EnrolmentStatus.Trial);
        enrolment.EnrolledAt.ShouldBe(Start);
        enrolment.TrialEndsAt.ShouldBe(Start + Trial);
        enrolment.AccessUntil.ShouldBe(Start + Trial);
        var started = enrolment.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TrialStarted>();
        started.EnrolmentId.ShouldBe(enrolment.Id);
        started.TrialEndsAt.ShouldBe(Start + Trial);
    }

    [Fact]
    public void A_trial_must_have_a_length()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Domain.Enrolment.StartTrial(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Start, TimeSpan.Zero));
    }

    [Fact]
    public void Access_lasts_until_the_trial_end_exclusive()
    {
        var enrolment = NewTrial();

        enrolment.HasAccess(Start).ShouldBeTrue();
        enrolment.HasAccess(Start + Trial - TimeSpan.FromSeconds(1)).ShouldBeTrue();
        enrolment.HasAccess(Start + Trial).ShouldBeFalse();
    }

    [Fact]
    public void The_timer_does_not_end_a_trial_early()
    {
        var enrolment = NewTrial();
        enrolment.ClearDomainEvents();

        enrolment.EndTrialIfDue(Start + Trial - TimeSpan.FromMinutes(1)).ShouldBeFalse();

        enrolment.Status.ShouldBe(EnrolmentStatus.Trial);
        enrolment.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void The_timer_ends_a_due_trial_once()
    {
        var enrolment = NewTrial();
        enrolment.ClearDomainEvents();
        var later = Start + Trial + TimeSpan.FromMinutes(3);

        enrolment.EndTrialIfDue(later).ShouldBeTrue();
        enrolment.EndTrialIfDue(later.AddHours(1)).ShouldBeFalse();

        enrolment.Status.ShouldBe(EnrolmentStatus.Ended);
        enrolment.EndedAt.ShouldBe(later);
        enrolment.IsOpen.ShouldBeFalse();
        enrolment.HasAccess(later).ShouldBeFalse();
        enrolment.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TrialEnded>();
    }

    [Fact]
    public void Ending_soon_is_noted_once_inside_the_notice_window()
    {
        var enrolment = NewTrial();
        enrolment.ClearDomainEvents();
        var notice = TimeSpan.FromDays(2);

        enrolment.NoteEndingSoon(Start + Trial - TimeSpan.FromDays(3), notice).ShouldBeFalse();
        enrolment.NoteEndingSoon(Start + Trial - TimeSpan.FromDays(1), notice).ShouldBeTrue();
        enrolment.NoteEndingSoon(Start + Trial - TimeSpan.FromHours(1), notice).ShouldBeFalse();

        enrolment.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TrialEndingSoon>();
    }

    [Fact]
    public void Ending_soon_is_not_sent_after_the_end()
    {
        var enrolment = NewTrial();

        enrolment.NoteEndingSoon(Start + Trial, TimeSpan.FromDays(2)).ShouldBeFalse();
    }

    [Fact]
    public void Due_dates_count_from_enrolment()
    {
        var enrolment = NewTrial();

        enrolment.DueAt(7).ShouldBe(Start.AddDays(7));
        enrolment.DueAt(null).ShouldBeNull();
    }

    [Fact]
    public void A_trial_claim_belongs_to_the_holder_who_started_it()
    {
        var enrolment = NewTrial();

        var claim = TrialClaim.For(enrolment);

        claim.HolderUserId.ShouldBe(enrolment.StartedByUserId);
        claim.EnrolmentId.ShouldBe(enrolment.Id);
        claim.ClaimedAt.ShouldBe(Start);
    }
}
