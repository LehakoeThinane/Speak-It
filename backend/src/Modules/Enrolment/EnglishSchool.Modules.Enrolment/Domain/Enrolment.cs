using EnglishSchool.Modules.Enrolment.Contracts;
using EnglishSchool.SharedKernel.Domain;

namespace EnglishSchool.Modules.Enrolment.Domain;

/// <summary>
/// Stage 3 states. Active, PastDue, Paused and Cancelling arrive with Billing in Stage 4 (hld §7); only a verified
/// payment webhook or a scheduled timer will move an enrolment between them.
/// </summary>
public enum EnrolmentStatus
{
    Trial,
    Ended,
}

/// <summary>
/// A learner's place on one course, pinned to one published version (D3) so their progress and deadlines never move
/// under them. Starting a trial is the one change a client call may make (D1); everything after that is a timer
/// (here) or a payment webhook (Stage 4).
/// </summary>
public sealed class Enrolment : AggregateRoot
{
    private Enrolment()
    {
    }

    public Guid AccountId { get; private set; }

    public Guid LearnerId { get; private set; }

    /// <summary>The learner's own Identity user, so a learner can find their enrolments without asking Identity.</summary>
    public Guid LearnerUserId { get; private set; }

    public Guid CourseId { get; private set; }

    public Guid CourseVersionId { get; private set; }

    /// <summary>The account holder who started it (gets the trial emails).</summary>
    public Guid StartedByUserId { get; private set; }

    public EnrolmentStatus Status { get; private set; }

    /// <summary>The start of the learner's course clock: unlock days and suggested due dates count from here.</summary>
    public DateTimeOffset EnrolledAt { get; private set; }

    public DateTimeOffset? TrialEndsAt { get; private set; }

    /// <summary>Access stops at this moment (exclusive). For a trial it is the trial's end.</summary>
    public DateTimeOffset? AccessUntil { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset? EndingNoticeSentAt { get; private set; }

    /// <summary>Concurrency token (PostgreSQL <c>xmin</c>), so the timer and a later payment can't overwrite each other.</summary>
    public uint RowVersion { get; private set; }

    public static Enrolment StartTrial(
        Guid accountId,
        Guid learnerId,
        Guid learnerUserId,
        Guid courseId,
        Guid courseVersionId,
        Guid startedByUserId,
        DateTimeOffset now,
        TimeSpan trialLength)
    {
        if (trialLength <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(trialLength), "A trial must last some time.");
        }

        var ends = now + trialLength;
        var enrolment = new Enrolment
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            LearnerId = learnerId,
            LearnerUserId = learnerUserId,
            CourseId = courseId,
            CourseVersionId = courseVersionId,
            StartedByUserId = startedByUserId,
            Status = EnrolmentStatus.Trial,
            EnrolledAt = now,
            TrialEndsAt = ends,
            AccessUntil = ends,
        };

        enrolment.Raise(new TrialStarted(
            Guid.CreateVersion7(), now, enrolment.Id, accountId, learnerId, courseId, courseVersionId, startedByUserId, ends));
        return enrolment;
    }

    public bool HasAccess(DateTimeOffset now) => Status == EnrolmentStatus.Trial && AccessUntil is { } until && now < until;

    /// <summary>Open enrolments block a second one for the same learner and course.</summary>
    public bool IsOpen => Status != EnrolmentStatus.Ended;

    /// <summary>The timer's job: ends a trial whose time is up. Returns false (and changes nothing) otherwise.</summary>
    public bool EndTrialIfDue(DateTimeOffset now)
    {
        if (Status != EnrolmentStatus.Trial || TrialEndsAt is not { } ends || now < ends)
        {
            return false;
        }

        Status = EnrolmentStatus.Ended;
        EndedAt = now;
        Raise(new TrialEnded(Guid.CreateVersion7(), now, Id, AccountId, LearnerId, CourseVersionId, StartedByUserId));
        return true;
    }

    /// <summary>Raises "ending soon" once, when the trial is within <paramref name="notice"/> of its end.</summary>
    public bool NoteEndingSoon(DateTimeOffset now, TimeSpan notice)
    {
        if (Status != EnrolmentStatus.Trial || EndingNoticeSentAt is not null || TrialEndsAt is not { } ends
            || now >= ends || ends - now > notice)
        {
            return false;
        }

        EndingNoticeSentAt = now;
        Raise(new TrialEndingSoon(Guid.CreateVersion7(), now, Id, AccountId, LearnerId, CourseVersionId, StartedByUserId, ends));
        return true;
    }

    /// <summary>A suggested deadline (D5): only a suggestion; nothing locks when it passes.</summary>
    public DateTimeOffset? DueAt(int? dueOffsetDays) => dueOffsetDays is { } days ? EnrolledAt.AddDays(days) : null;
}

/// <summary>Marks that an account holder has used their one free trial (D2). The holder's user ID is the key.</summary>
public sealed class TrialClaim
{
    private TrialClaim()
    {
    }

    public Guid HolderUserId { get; private set; }

    public Guid EnrolmentId { get; private set; }

    public DateTimeOffset ClaimedAt { get; private set; }

    public static TrialClaim For(Enrolment enrolment) => new()
    {
        HolderUserId = enrolment.StartedByUserId,
        EnrolmentId = enrolment.Id,
        ClaimedAt = enrolment.EnrolledAt,
    };
}
