using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>
/// One version of a course's content, and the aggregate root for its modules and items (D4).
/// Draft → (submit) InReview → (publish) Published → (retire) Retired; InReview → (return) Draft.
/// Only a Draft can be edited. Every change touches <see cref="UpdatedAt"/>, so the row version changes and two
/// admins editing at once get a concurrency conflict instead of overwriting each other (D9).
/// </summary>
public sealed class CourseVersion : AggregateRoot
{
    public const int ReviewCommentMaxLength = 2000;

    private readonly List<CourseModule> _modules = [];

    private CourseVersion()
    {
    }

    public Guid CourseId { get; private set; }

    /// <summary>1, 2, 3… per course.</summary>
    public int Number { get; private set; }

    public VersionStatus Status { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public Guid? SubmittedByUserId { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    public Guid? ReviewedByUserId { get; private set; }

    public DateTimeOffset? ReviewedAt { get; private set; }

    /// <summary>Why the reviewer returned it; cleared when it is submitted again.</summary>
    public string? ReviewComment { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public DateTimeOffset? RetiredAt { get; private set; }

    /// <summary>Concurrency token (PostgreSQL <c>xmin</c>).</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Modules in learner order.</summary>
    public IReadOnlyList<CourseModule> Modules => _modules.OrderBy(m => m.SortOrder).ToList();

    public bool IsEditable => Status == VersionStatus.Draft;

    /// <summary>The first version of a new course: an empty draft.</summary>
    public static CourseVersion CreateFirst(Guid courseId, Guid userId, DateTimeOffset now) =>
        New(courseId, 1, userId, now);

    /// <summary>"New version": a draft that deep-copies a published version, with new IDs throughout.</summary>
    public static Result<CourseVersion> CreateDraftFrom(
        CourseVersion source, int number, Guid userId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Status != VersionStatus.Published)
        {
            return CatalogueErrors.VersionNotPublished;
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(number, source.Number);
        var draft = New(source.CourseId, number, userId, now);
        draft._modules.AddRange(source._modules.Select(m => m.CopyTo(draft.Id)));
        return draft;
    }

    private static CourseVersion New(Guid courseId, int number, Guid userId, DateTimeOffset now) => new()
    {
        Id = NewId(),
        CourseId = courseId,
        Number = number,
        Status = VersionStatus.Draft,
        CreatedByUserId = userId,
        CreatedAt = now,
        UpdatedAt = now,
    };

    // ---- Editing (Draft only) ----

    public Result<CourseModule> AddModule(string title, int week, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var module = CourseModule.Create(Id, title, week);
        module.SortOrder = _modules.Count;
        _modules.Add(module);
        Touch(now);
        return module;
    }

    public Result UpdateModule(Guid moduleId, string title, int week, DateTimeOffset now) =>
        EditModule(moduleId, now, m => m.Rename(title, week));

    public Result RemoveModule(Guid moduleId, DateTimeOffset now) =>
        EditModule(moduleId, now, m =>
        {
            _modules.Remove(m);
            Renumber(Modules);
        });

    /// <summary>Sets the whole module order at once. <paramref name="order"/> must list every module exactly once.</summary>
    public Result ReorderModules(IReadOnlyList<Guid> order, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        if (!IsPermutation(order, _modules.Select(m => m.Id)))
        {
            return CatalogueErrors.OrderMismatch;
        }

        Renumber(order.Select(id => _modules.First(m => m.Id == id)).ToList());
        Touch(now);
        return Result.Success();
    }

    public Result<LessonItem> AddItem(Guid moduleId, LessonItemType type, LessonItemDetails details, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var module = FindModule(moduleId);
        if (module is null)
        {
            return CatalogueErrors.ModuleNotFound;
        }

        var created = LessonItem.Create(module.Id, type, details);
        if (created.IsFailure)
        {
            return created.Error;
        }

        module.Insert(created.Value, index: null);
        Touch(now);
        return created.Value;
    }

    public Result UpdateItem(Guid itemId, LessonItemDetails details, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var (_, item) = FindItem(itemId);
        if (item is null)
        {
            return CatalogueErrors.ItemNotFound;
        }

        var applied = item.Apply(details);
        if (applied.IsSuccess)
        {
            Touch(now);
        }

        return applied;
    }

    public Result RemoveItem(Guid itemId, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var (module, item) = FindItem(itemId);
        if (module is null || item is null)
        {
            return CatalogueErrors.ItemNotFound;
        }

        module.Remove(item);
        Touch(now);
        return Result.Success();
    }

    /// <summary>Sets the whole item order of one module. <paramref name="order"/> must list each of its items once.</summary>
    public Result ReorderItems(Guid moduleId, IReadOnlyList<Guid> order, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var module = FindModule(moduleId);
        if (module is null)
        {
            return CatalogueErrors.ModuleNotFound;
        }

        var items = module.Items;
        if (!IsPermutation(order, items.Select(i => i.Id)))
        {
            return CatalogueErrors.OrderMismatch;
        }

        CourseModule.Renumber(order.Select(id => items.First(i => i.Id == id)).ToList());
        Touch(now);
        return Result.Success();
    }

    /// <summary>Moves an item to another module (or within its own) at <paramref name="index"/>.</summary>
    public Result MoveItem(Guid itemId, Guid toModuleId, int index, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var (from, item) = FindItem(itemId);
        if (from is null || item is null)
        {
            return CatalogueErrors.ItemNotFound;
        }

        var to = FindModule(toModuleId);
        if (to is null)
        {
            return CatalogueErrors.ModuleNotFound;
        }

        from.Remove(item);
        to.Insert(item, index);
        Touch(now);
        return Result.Success();
    }

    // ---- Workflow ----

    /// <summary>
    /// Freezes the draft for review, if it is complete enough for learners. <paramref name="readyVideos"/> are the
    /// media IDs that Media reports as Ready; every video item must point at one of them.
    /// </summary>
    public Result Submit(Guid userId, DateTimeOffset now, IReadOnlySet<Guid> readyVideos)
    {
        if (Status != VersionStatus.Draft)
        {
            return CatalogueErrors.VersionNotDraft;
        }

        var problems = FindProblems(readyVideos);
        if (problems.Count > 0)
        {
            return CatalogueErrors.VersionIncomplete(problems);
        }

        Status = VersionStatus.InReview;
        SubmittedByUserId = userId;
        SubmittedAt = now;
        ReviewedByUserId = null;
        ReviewedAt = null;
        ReviewComment = null;
        Touch(now);
        return Result.Success();
    }

    /// <summary>Sends it back to Draft with a comment. Anyone allowed to review may return it, including the author.</summary>
    public Result Return(Guid reviewerUserId, string comment, DateTimeOffset now)
    {
        if (Status != VersionStatus.InReview)
        {
            return CatalogueErrors.VersionNotInReview;
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            return CatalogueErrors.ReturnCommentRequired;
        }

        Status = VersionStatus.Draft;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
        ReviewComment = comment.Trim();
        Touch(now);
        return Result.Success();
    }

    /// <summary>
    /// Publishes: renders readings to safe HTML with <paramref name="renderMarkdown"/>, makes the version immutable
    /// and raises <see cref="CourseVersionPublished"/>. With <paramref name="requireSecondReviewer"/> (D5) the
    /// reviewer must not be the person who submitted it.
    /// </summary>
    public Result Publish(
        Guid reviewerUserId, bool requireSecondReviewer, Func<string, string> renderMarkdown, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(renderMarkdown);
        if (Status != VersionStatus.InReview)
        {
            return CatalogueErrors.VersionNotInReview;
        }

        if (requireSecondReviewer && reviewerUserId == SubmittedByUserId)
        {
            return CatalogueErrors.SecondReviewerRequired;
        }

        foreach (var item in _modules.SelectMany(m => m.Items))
        {
            item.Render(renderMarkdown);
        }

        Status = VersionStatus.Published;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
        PublishedAt = now;
        Touch(now);
        Raise(new CourseVersionPublished(Guid.CreateVersion7(), now, CourseId, Id, Number, reviewerUserId));
        return Result.Success();
    }

    /// <summary>Takes a published version off sale. It stays readable for learners already on it.</summary>
    public Result Retire(DateTimeOffset now)
    {
        if (Status != VersionStatus.Published)
        {
            return CatalogueErrors.VersionNotPublished;
        }

        Status = VersionStatus.Retired;
        RetiredAt = now;
        Touch(now);
        return Result.Success();
    }

    /// <summary>What stops this version going to review, keyed by "version" or a module/item ID.</summary>
    public IReadOnlyDictionary<string, string[]> FindProblems(IReadOnlySet<Guid> readyVideos)
    {
        var problems = new Dictionary<string, string[]>();
        var modules = Modules;
        if (modules.Count == 0)
        {
            problems["version"] = [CatalogueErrors.NoModules];
            return problems;
        }

        var isFirstItem = true;
        foreach (var module in modules)
        {
            if (module.Items.Count == 0)
            {
                problems[module.Id.ToString()] = [CatalogueErrors.ModuleEmpty];
            }

            foreach (var item in module.Items)
            {
                var codes = new List<string>();
                if (item.Type == LessonItemType.Video && item.MediaId is null)
                {
                    codes.Add(CatalogueErrors.VideoMissing);
                }
                else if (item.Type == LessonItemType.Video && !readyVideos.Contains(item.MediaId!.Value))
                {
                    codes.Add(CatalogueErrors.VideoNotReady);
                }

                if (item.Type == LessonItemType.Reading && string.IsNullOrWhiteSpace(item.BodyMarkdown))
                {
                    codes.Add(CatalogueErrors.ReadingEmpty);
                }

                if (isFirstItem && item.UnlockRule.Kind == UnlockKind.AfterPrevious)
                {
                    codes.Add(CatalogueErrors.NoPreviousItem);
                }

                if (codes.Count > 0)
                {
                    problems[item.Id.ToString()] = [.. codes];
                }

                isFirstItem = false;
            }
        }

        return problems;
    }

    private Result EditModule(Guid moduleId, DateTimeOffset now, Action<CourseModule> edit)
    {
        if (!IsEditable)
        {
            return CatalogueErrors.VersionNotEditable;
        }

        var module = FindModule(moduleId);
        if (module is null)
        {
            return CatalogueErrors.ModuleNotFound;
        }

        edit(module);
        Touch(now);
        return Result.Success();
    }

    /// <summary>The media IDs of this version's video items, to ask Media which are ready.</summary>
    public IReadOnlyCollection<Guid> VideoMediaIds() =>
        _modules.SelectMany(m => m.Items)
            .Where(i => i.Type == LessonItemType.Video && i.MediaId is not null)
            .Select(i => i.MediaId!.Value)
            .Distinct()
            .ToList();

    private CourseModule? FindModule(Guid moduleId) => _modules.Find(m => m.Id == moduleId);

    private (CourseModule? Module, LessonItem? Item) FindItem(Guid itemId)
    {
        foreach (var module in _modules)
        {
            if (module.FindItem(itemId) is { } item)
            {
                return (module, item);
            }
        }

        return (null, null);
    }

    private static void Renumber(IReadOnlyList<CourseModule> ordered)
    {
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].SortOrder = i;
        }
    }

    private static bool IsPermutation(IReadOnlyList<Guid> order, IEnumerable<Guid> current)
    {
        var expected = current.ToHashSet();
        return order.Count == expected.Count && order.ToHashSet().SetEquals(expected);
    }

    private void Touch(DateTimeOffset now) => UpdatedAt = now;
}
