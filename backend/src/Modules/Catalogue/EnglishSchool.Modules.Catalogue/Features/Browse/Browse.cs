using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Catalogue.Features.Browse;

/// <summary>A course as learners see it in the catalogue: its current published version only (Stage 3 D10).</summary>
public sealed record PublishedCourseSummary(
    Guid Id,
    string Slug,
    string Title,
    string Summary,
    string Level,
    string TrackCode,
    Guid CourseVersionId,
    int Weeks,
    int ItemCount,
    int TotalMinutes);

/// <summary>
/// The outline learners see before (and after) enrolling. No lesson content: readings and media come from
/// Enrolment, which decides who may open what.
/// </summary>
public sealed record PublishedCourseDetail(PublishedCourseSummary Course, IReadOnlyList<BrowseModule> Modules);

public sealed record BrowseModule(Guid Id, int Week, string Title, IReadOnlyList<BrowseItem> Items);

public sealed record BrowseItem(Guid Id, string Type, string Title, int EstimatedMinutes, bool IsFreePreview, bool IsGraded);

internal sealed class BrowseHandler(CatalogueModuleDbContext db, ICatalogueModule catalogue)
{
    public async Task<IReadOnlyList<PublishedCourseSummary>> ListAsync(CancellationToken ct)
    {
        var current = await CurrentVersionsAsync(null, ct);
        var result = new List<PublishedCourseSummary>(current.Count);
        foreach (var (course, trackCode, versionId) in current)
        {
            var outline = await catalogue.GetPublishedOutlineAsync(versionId, ct);
            if (outline is not null)
            {
                result.Add(Summary(course, trackCode, outline));
            }
        }

        return result;
    }

    public async Task<Result<PublishedCourseDetail>> GetAsync(Guid courseId, CancellationToken ct)
    {
        var current = await CurrentVersionsAsync(courseId, ct);
        if (current.Count == 0)
        {
            return CatalogueErrors.CourseNotFound;
        }

        var (course, trackCode, versionId) = current[0];
        var outline = await catalogue.GetPublishedOutlineAsync(versionId, ct);
        if (outline is null)
        {
            return CatalogueErrors.CourseNotFound;
        }

        return new PublishedCourseDetail(
            Summary(course, trackCode, outline),
            outline.Modules.Select(m => new BrowseModule(m.Id, m.Week, m.Title,
                m.Items.Select(i => new BrowseItem(i.Id, i.Type, i.Title, i.EstimatedMinutes, i.IsFreePreview, i.IsGraded))
                    .ToList())).ToList());
    }

    /// <summary>Each course with a published version, paired with its newest published version, in track then level order.</summary>
    private async Task<List<(Course Course, string TrackCode, Guid VersionId)>> CurrentVersionsAsync(Guid? courseId, CancellationToken ct)
    {
        var rows = await (
                from course in db.Courses.AsNoTracking()
                join track in db.Tracks.AsNoTracking() on course.TrackId equals track.Id
                where courseId == null || course.Id == courseId
                let versionId = db.CourseVersions
                    .Where(v => v.CourseId == course.Id && v.Status == VersionStatus.Published)
                    .OrderByDescending(v => v.Number)
                    .Select(v => (Guid?)v.Id)
                    .FirstOrDefault()
                where versionId != null
                orderby track.SortOrder, course.Level, course.Title
                select new { Course = course, track.Code, VersionId = versionId!.Value })
            .ToListAsync(ct);

        return rows.Select(r => (r.Course, r.Code, r.VersionId)).ToList();
    }

    private static PublishedCourseSummary Summary(Course course, string trackCode, PublishedOutline outline)
    {
        var items = outline.Modules.SelectMany(m => m.Items).ToList();
        return new PublishedCourseSummary(
            course.Id, course.Slug, course.Title, course.Summary, course.Level.ToString(), trackCode,
            outline.CourseVersionId, outline.Modules.Select(m => m.Week).Distinct().Count(), items.Count,
            items.Sum(i => i.EstimatedMinutes));
    }
}

internal static class BrowseEndpoints
{
    /// <summary>Learner-facing catalogue: any signed-in user (Stage 3 D10), published versions only.</summary>
    public static void MapBrowseEndpoints(this IEndpointRouteBuilder api)
    {
        var courses = api.MapGroup("/courses")
            .WithTags("Courses")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        courses.MapGet("/", async (BrowseHandler handler, CancellationToken ct) => TypedResults.Ok(await handler.ListAsync(ct)))
            .WithName("BrowseCourses")
            .WithSummary("Published courses");

        courses.MapGet("/{courseId:guid}", async (Guid courseId, BrowseHandler handler, CancellationToken ct) =>
                (await handler.GetAsync(courseId, ct)).Match(detail => TypedResults.Ok(detail)))
            .WithName("GetPublishedCourse")
            .WithSummary("A published course and its outline (no lesson content)")
            .Produces<PublishedCourseDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
