namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>Common European Framework of Reference level of a course.</summary>
public enum CefrLevel
{
    A1,
    A2,
    B1,
    B2,
    C1,
    C2,
}

/// <summary>
/// Life cycle of a course version: Draft → InReview → Published → Retired. InReview can go back to Draft
/// ("returned"). Only a Draft can be edited; Published and Retired are immutable.
/// </summary>
public enum VersionStatus
{
    Draft,
    InReview,
    Published,
    Retired,
}

/// <summary>
/// What a lesson item is. Quiz, Assignment and Speaking are placeholders in Stage 2: their content arrives in
/// Stage 5, but an author can already place them in the outline.
/// </summary>
public enum LessonItemType
{
    Video,
    Reading,
    Download,
    Quiz,
    Assignment,
    Speaking,
}

/// <summary>When a learner may open an item. Catalogue stores and validates the rule; Enrolment evaluates it.</summary>
public enum UnlockKind
{
    /// <summary>Open from the start.</summary>
    Always,

    /// <summary>Open once the previous item in the course is completed.</summary>
    AfterPrevious,

    /// <summary>Open a number of days after enrolment.</summary>
    AfterDays,
}
