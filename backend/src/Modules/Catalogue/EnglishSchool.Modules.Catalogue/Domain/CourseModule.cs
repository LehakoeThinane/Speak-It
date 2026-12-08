using EnglishSchool.SharedKernel.Domain;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>
/// A unit of a course version, usually one suggested week. Named CourseModule so it is not confused with the
/// code modules of the monolith. Changed only through its <see cref="CourseVersion"/>.
/// </summary>
public sealed class CourseModule : Entity
{
    public const int TitleMaxLength = 200;
    public const int MaxWeek = 104;

    private readonly List<LessonItem> _items = [];

    private CourseModule()
    {
    }

    public Guid CourseVersionId { get; private set; }

    /// <summary>Suggested week of study, from 1.</summary>
    public int Week { get; private set; }

    public int SortOrder { get; internal set; }

    public string Title { get; private set; } = string.Empty;

    /// <summary>Items in learner order.</summary>
    public IReadOnlyList<LessonItem> Items => _items.OrderBy(i => i.SortOrder).ToList();

    internal static CourseModule Create(Guid courseVersionId, string title, int week) =>
        new CourseModule { Id = NewId(), CourseVersionId = courseVersionId }.Rename(title, week);

    internal CourseModule Rename(string title, int week)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfLessThan(week, 1);
        Title = title.Trim();
        Week = week;
        return this;
    }

    internal LessonItem? FindItem(Guid itemId) => _items.Find(i => i.Id == itemId);

    /// <summary>Inserts at <paramref name="index"/> (clamped; null = end) and renumbers.</summary>
    internal void Insert(LessonItem item, int? index)
    {
        var ordered = Items.ToList();
        ordered.Insert(Math.Clamp(index ?? ordered.Count, 0, ordered.Count), item);
        _items.Add(item);
        item.MoveTo(Id);
        Renumber(ordered);
    }

    internal void Remove(LessonItem item)
    {
        _items.Remove(item);
        Renumber(Items);
    }

    internal static void Renumber(IReadOnlyList<LessonItem> ordered)
    {
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].SortOrder = i;
        }
    }

    internal CourseModule CopyTo(Guid courseVersionId)
    {
        var copy = new CourseModule
        {
            Id = NewId(),
            CourseVersionId = courseVersionId,
            Week = Week,
            SortOrder = SortOrder,
            Title = Title,
        };
        copy._items.AddRange(_items.Select(i => i.CopyTo(copy.Id)));
        return copy;
    }
}
