using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.Modules.Enrolment.Contracts;

// Integration events published by Enrolment. They carry IDs and facts only: no names or emails.

/// <summary>An account holder started a free trial for one of their learners (Stage 3 plan, D1 and D2).</summary>
public sealed record TrialStarted(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid EnrolmentId,
    Guid AccountId,
    Guid LearnerId,
    Guid CourseId,
    Guid CourseVersionId,
    Guid StartedByUserId,
    DateTimeOffset TrialEndsAt) : IIntegrationEvent;

/// <summary>A trial ends soon (sent once, a set time before the end).</summary>
public sealed record TrialEndingSoon(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid EnrolmentId,
    Guid AccountId,
    Guid LearnerId,
    Guid CourseVersionId,
    Guid StartedByUserId,
    DateTimeOffset TrialEndsAt) : IIntegrationEvent;

/// <summary>A trial ended unpaid and access closed. Only the scheduled timer raises this.</summary>
public sealed record TrialEnded(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid EnrolmentId,
    Guid AccountId,
    Guid LearnerId,
    Guid CourseVersionId,
    Guid StartedByUserId) : IIntegrationEvent;
