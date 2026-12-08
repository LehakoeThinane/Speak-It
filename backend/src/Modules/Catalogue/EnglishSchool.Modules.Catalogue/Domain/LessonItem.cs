using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>The editable fields of a lesson item. The type is fixed when the item is created.</summary>
public sealed record LessonItemDetails(
    string Title,
    bool IsGraded,
    bool IsFreePreview,
    int EstimatedMinutes,
    int? DueOffsetDays,
    UnlockRule UnlockRule,
    Guid? MediaId,
    string? BodyMarkdown);

/// <summary>
/// One thing a learner does in a module: watch a video, read, download a file, or (later) take a quiz, hand in an
/// assignment or record speaking. Changed only through its <see cref="CourseVersion"/>.
/// </summary>
public sealed class LessonItem : Entity
{
    public const int TitleMaxLength = 200;
    public const int MaxEstimatedMinutes = 600;
    public const int MaxDueOffsetDays = 365;
    public const int BodyMaxLength = 100_000;

    private LessonItem()
    {
    }

    public Guid ModuleId { get; private set; }

    public LessonItemType Type { get; private set; }

    public int SortOrder { get; internal set; }

    public string Title { get; private set; } = string.Empty;

    /// <summary>Counts towards the learner's marks. Only quizzes, assignments and speaking can be graded.</summary>
    public bool IsGraded { get; private set; }

    /// <summary>Open to anyone, enrolled or not; ignores the unlock rule.</summary>
    public bool IsFreePreview { get; private set; }

    public int EstimatedMinutes { get; private set; }

    /// <summary>Suggested deadline, in days after enrolment. Null means no suggested deadline.</summary>
    public int? DueOffsetDays { get; private set; }

    public UnlockRule UnlockRule { get; private set; } = UnlockRule.Always;

    /// <summary>The Media module's video or file record (a plain ID, no foreign key across modules).</summary>
    public Guid? MediaId { get; private set; }

    /// <summary>Reading content as the author wrote it.</summary>
    public string? BodyMarkdown { get; private set; }

    /// <summary>Safe HTML rendered from <see cref="BodyMarkdown"/> when the version is published.</summary>
    public string? BodyHtml { get; private set; }

    public static bool CanBeGraded(LessonItemType type) =>
        type is LessonItemType.Quiz or LessonItemType.Assignment or LessonItemType.Speaking;

    public static bool HasMedia(LessonItemType type) => type is LessonItemType.Video or LessonItemType.Download;

    public static bool HasBody(LessonItemType type) => type is LessonItemType.Reading;

    internal static Result<LessonItem> Create(Guid moduleId, LessonItemType type, LessonItemDetails details)
    {
        var item = new LessonItem { Id = NewId(), ModuleId = moduleId, Type = type };
        var applied = item.Apply(details);
        return applied.IsSuccess ? item : applied.Error;
    }

    /// <summary>Checks the details fit this item's type, then applies them all or none.</summary>
    internal Result Apply(LessonItemDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Title);
        ArgumentNullException.ThrowIfNull(details.UnlockRule);

        if (details.IsGraded && !CanBeGraded(Type))
        {
            return CatalogueErrors.FieldNotForType("isGraded", Type);
        }

        if (details.MediaId is not null && !HasMedia(Type))
        {
            return CatalogueErrors.FieldNotForType("mediaId", Type);
        }

        if (details.BodyMarkdown is not null && !HasBody(Type))
        {
            return CatalogueErrors.FieldNotForType("bodyMarkdown", Type);
        }

        Title = details.Title.Trim();
        IsGraded = details.IsGraded;
        IsFreePreview = details.IsFreePreview;
        EstimatedMinutes = details.EstimatedMinutes;
        DueOffsetDays = details.DueOffsetDays;
        UnlockRule = details.UnlockRule;
        MediaId = details.MediaId;
        BodyMarkdown = details.BodyMarkdown;
        BodyHtml = null; // re-rendered on publish
        return Result.Success();
    }

    internal void MoveTo(Guid moduleId) => ModuleId = moduleId;

    internal void Render(Func<string, string> renderMarkdown) =>
        BodyHtml = BodyMarkdown is null ? null : renderMarkdown(BodyMarkdown);

    internal LessonItem CopyTo(Guid moduleId) => new()
    {
        Id = NewId(),
        ModuleId = moduleId,
        Type = Type,
        SortOrder = SortOrder,
        Title = Title,
        IsGraded = IsGraded,
        IsFreePreview = IsFreePreview,
        EstimatedMinutes = EstimatedMinutes,
        DueOffsetDays = DueOffsetDays,
        UnlockRule = UnlockRule,
        MediaId = MediaId,
        BodyMarkdown = BodyMarkdown,
    };

    internal LessonItemDetails Details => new(
        Title, IsGraded, IsFreePreview, EstimatedMinutes, DueOffsetDays, UnlockRule, MediaId, BodyMarkdown);
}
