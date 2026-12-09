using EnglishSchool.Modules.Catalogue.Domain;

namespace EnglishSchool.Modules.Catalogue.Features.Shared;

/// <summary>An unlock rule on the wire. <see cref="Kind"/> is "Always", "AfterPrevious" or "AfterDays".</summary>
public sealed record UnlockRuleDto(string Kind, int? Days);

public sealed record LessonItemDto(
    Guid Id,
    string Type,
    string Title,
    bool IsGraded,
    bool IsFreePreview,
    int EstimatedMinutes,
    int? DueOffsetDays,
    UnlockRuleDto UnlockRule,
    Guid? MediaId,
    string? BodyMarkdown,
    string? BodyHtml);

public sealed record CourseModuleDto(Guid Id, int Week, string Title, IReadOnlyList<LessonItemDto> Items);

/// <summary>
/// A version with its whole outline. <see cref="RowVersion"/> is also sent as the <c>ETag</c> header; send it back in
/// <c>If-Match</c> on every change. <see cref="Problems"/> is what would stop it going to review (empty when ready).
/// </summary>
public sealed record CourseVersionDetail(
    Guid Id,
    Guid CourseId,
    int Number,
    string Status,
    uint RowVersion,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    Guid? SubmittedByUserId,
    DateTimeOffset? SubmittedAt,
    Guid? ReviewedByUserId,
    DateTimeOffset? ReviewedAt,
    string? ReviewComment,
    DateTimeOffset? PublishedAt,
    DateTimeOffset? RetiredAt,
    IReadOnlyList<CourseModuleDto> Modules,
    IReadOnlyDictionary<string, string[]> Problems);

public sealed record CourseVersionSummary(Guid Id, int Number, string Status, DateTimeOffset UpdatedAt, DateTimeOffset? PublishedAt);

public sealed record CourseDetail(
    Guid Id,
    Guid TrackId,
    string Level,
    string Slug,
    string Title,
    string Summary,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    uint RowVersion,
    IReadOnlyList<CourseVersionSummary> Versions);

internal static class Mapping
{
    public static UnlockRuleDto ToDto(this UnlockRule rule) => new(rule.Kind.ToString(), rule.Days);

    public static LessonItemDto ToDto(this LessonItem i) => new(
        i.Id, i.Type.ToString(), i.Title, i.IsGraded, i.IsFreePreview, i.EstimatedMinutes, i.DueOffsetDays,
        i.UnlockRule.ToDto(), i.MediaId, i.BodyMarkdown, i.BodyHtml);

    public static CourseVersionDetail ToDetail(this CourseVersion v, IReadOnlySet<Guid> readyVideos) => new(
        v.Id, v.CourseId, v.Number, v.Status.ToString(), v.RowVersion, v.CreatedByUserId, v.CreatedAt, v.UpdatedAt,
        v.SubmittedByUserId, v.SubmittedAt, v.ReviewedByUserId, v.ReviewedAt, v.ReviewComment, v.PublishedAt,
        v.RetiredAt,
        v.Modules.Select(m => new CourseModuleDto(m.Id, m.Week, m.Title, m.Items.Select(ToDto).ToList())).ToList(),
        v.Status == VersionStatus.Draft ? v.FindProblems(readyVideos) : new Dictionary<string, string[]>());

    public static CourseVersionSummary ToSummary(this CourseVersion v) =>
        new(v.Id, v.Number, v.Status.ToString(), v.UpdatedAt, v.PublishedAt);

    public static CourseDetail ToDetail(this Course c, IEnumerable<CourseVersion> versions) => new(
        c.Id, c.TrackId, c.Level.ToString(), c.Slug, c.Title, c.Summary, c.CreatedAt, c.UpdatedAt, c.RowVersion,
        versions.OrderByDescending(v => v.Number).Select(ToSummary).ToList());
}
