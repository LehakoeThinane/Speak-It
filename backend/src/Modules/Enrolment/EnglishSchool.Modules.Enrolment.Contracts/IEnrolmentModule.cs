namespace EnglishSchool.Modules.Enrolment.Contracts;

/// <summary>
/// What other modules may ask Enrolment. Enrolment is the only place that answers "may this learner open this
/// item?" (CLAUDE.md); the per-item answer arrives with the Learning module in Stage 3 step 3.
/// </summary>
public interface IEnrolmentModule
{
    /// <summary>The learner's enrolment on a course version, whatever its status, or null if there is none.</summary>
    Task<EnrolmentInfo?> GetEnrolmentAsync(Guid learnerId, Guid courseVersionId, CancellationToken cancellationToken);

    /// <summary>All of a learner's enrolments, newest first.</summary>
    Task<IReadOnlyList<EnrolmentInfo>> GetEnrolmentsAsync(Guid learnerId, CancellationToken cancellationToken);
}

/// <summary>
/// <see cref="Status"/> is "Trial" or "Ended" in Stage 3 (paid states arrive with Billing in Stage 4).
/// <see cref="HasAccess"/> is worked out at the time of the call.
/// </summary>
public sealed record EnrolmentInfo(
    Guid Id,
    Guid AccountId,
    Guid LearnerId,
    Guid CourseId,
    Guid CourseVersionId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? AccessUntil,
    bool HasAccess);
