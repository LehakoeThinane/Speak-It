using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Enrolment.Domain;

/// <summary>Stable error codes; the front end translates them under <c>errors.enrolment.*</c>.</summary>
public static class EnrolmentErrors
{
    public static readonly Error HolderOnly = Error.Forbidden(
        "enrolment.holder_only", "Only the account holder can start a trial.");

    /// <summary>Same answer for another account's learner and a learner that doesn't exist (ADR 0010).</summary>
    public static readonly Error LearnerNotFound = Error.NotFound(
        "enrolment.learner_not_found", "We couldn't find that learner on your account.");

    public static readonly Error CourseNotAvailable = Error.NotFound(
        "enrolment.course_not_available", "That course isn't open for enrolment.");

    public static readonly Error AlreadyEnrolled = Error.Conflict(
        "enrolment.already_enrolled", "This learner is already enrolled on this course.");

    public static readonly Error TrialUsed = Error.Conflict(
        "enrolment.trial_used", "This account has already used its free trial.");
}
