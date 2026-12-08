using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.Modules.Catalogue.Contracts;

// Integration events published by Catalogue. They carry IDs and facts only.

/// <summary>
/// A course version was published and is now immutable. Enrolment (Stage 3) decides what happens to learners on
/// older versions; nothing is retired automatically.
/// </summary>
public sealed record CourseVersionPublished(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid CourseId,
    Guid CourseVersionId,
    int VersionNumber,
    Guid PublishedByUserId) : IIntegrationEvent;
