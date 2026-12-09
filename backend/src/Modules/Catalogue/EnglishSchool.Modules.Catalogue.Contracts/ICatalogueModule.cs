namespace EnglishSchool.Modules.Catalogue.Contracts;

/// <summary>
/// What other modules (Enrolment first, in Stage 3) may ask Catalogue. Only published or retired versions are
/// visible here; drafts never leave the module. Enum-like values are strings.
/// </summary>
public interface ICatalogueModule
{
    /// <summary>The outline of a published (or retired) version, or null if there is none.</summary>
    Task<PublishedOutline?> GetPublishedOutlineAsync(Guid courseVersionId, CancellationToken cancellationToken);

    /// <summary>One item of a published (or retired) version, or null if there is none.</summary>
    Task<PublishedItem?> GetItemAsync(Guid itemId, CancellationToken cancellationToken);

    /// <summary>
    /// The version new learners should get: the newest <b>Published</b> (not retired) version of the course, or null
    /// if the course doesn't exist or has none.
    /// </summary>
    Task<Guid?> GetCurrentVersionIdAsync(Guid courseId, CancellationToken cancellationToken);
}

/// <summary><see cref="Status"/> is "Published" or "Retired".</summary>
public sealed record PublishedOutline(
    Guid CourseVersionId,
    Guid CourseId,
    string CourseTitle,
    int VersionNumber,
    string Status,
    DateTimeOffset PublishedAt,
    IReadOnlyList<PublishedModule> Modules);

public sealed record PublishedModule(Guid Id, int Week, string Title, IReadOnlyList<PublishedItem> Items);

/// <summary>
/// <see cref="Type"/> is Video, Reading, Download, Quiz, Assignment or Speaking. <see cref="UnlockKind"/> is Always,
/// AfterPrevious or AfterDays (with <see cref="UnlockDays"/>). Free-preview items ignore the unlock rule.
/// </summary>
public sealed record PublishedItem(
    Guid Id,
    Guid CourseVersionId,
    Guid ModuleId,
    int Position,
    string Type,
    string Title,
    bool IsGraded,
    bool IsFreePreview,
    int EstimatedMinutes,
    int? DueOffsetDays,
    string UnlockKind,
    int? UnlockDays,
    Guid? MediaId,
    string? BodyHtml);
