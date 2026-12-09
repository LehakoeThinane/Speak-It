using System.Text.RegularExpressions;
using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>
/// A course in a track at one CEFR level. Its content lives in <see cref="CourseVersion"/>s; the course itself only
/// holds what stays the same across versions. The slug never changes once created, so links keep working.
/// </summary>
public sealed partial class Course : AggregateRoot
{
    public const int SlugMaxLength = 100;
    public const int TitleMaxLength = 200;
    public const int SummaryMaxLength = 2000;

    private Course()
    {
    }

    public Guid TrackId { get; private set; }

    public CefrLevel Level { get; private set; }

    public string Slug { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string Summary { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Concurrency token (PostgreSQL <c>xmin</c>), sent as the course's ETag.</summary>
    public uint RowVersion { get; private set; }

    public static bool IsValidSlug(string? slug) =>
        slug is { Length: > 0 and <= SlugMaxLength } && SlugPattern().IsMatch(slug);

    public static Result<Course> Create(
        Guid trackId, CefrLevel level, string slug, string title, string summary, DateTimeOffset now)
    {
        if (!IsValidSlug(slug))
        {
            return CatalogueErrors.SlugInvalid;
        }

        var course = new Course { Id = NewId(), Slug = slug, CreatedAt = now };
        course.Update(trackId, level, title, summary, now);
        return course;
    }

    public void Update(Guid trackId, CefrLevel level, string title, string summary, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        TrackId = trackId;
        Level = level;
        Title = title.Trim();
        Summary = summary?.Trim() ?? string.Empty;
        UpdatedAt = now;
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
