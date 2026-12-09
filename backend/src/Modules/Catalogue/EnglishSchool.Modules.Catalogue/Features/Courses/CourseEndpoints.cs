using EnglishSchool.Modules.Catalogue.Features.Shared;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Catalogue.Features.Courses;

internal static class CourseEndpoints
{
    public static void MapCourseEndpoints(this IEndpointRouteBuilder catalogue)
    {
        catalogue.MapGet("/tracks", async (CatalogueModuleDbContext db, CancellationToken ct) =>
                TypedResults.Ok(await db.Tracks.AsNoTracking().OrderBy(t => t.SortOrder)
                    .Select(t => new TrackDto(t.Id, t.Code)).ToListAsync(ct)))
            .WithName("ListTracks")
            .WithSummary("All tracks, in display order");

        catalogue.MapGet("/courses", async (CourseHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.ListAsync(ct)))
            .WithName("ListCourses")
            .WithSummary("All courses with their open and live versions");

        catalogue.MapPost("/courses", async (CreateCourseRequest request, CourseHandler handler, CancellationToken ct) =>
                (await handler.CreateAsync(request, ct)).Match(r =>
                    TypedResults.Created($"/api/v1/catalogue/courses/{r.Course.Id}", r)))
            .WithValidation<CreateCourseRequest>()
            .WithName("CreateCourse")
            .WithSummary("Create a course with an empty first draft")
            .Produces<CreateCourseResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        catalogue.MapGet("/courses/{courseId:guid}", async (Guid courseId, CourseHandler handler, HttpContext http, CancellationToken ct) =>
                (await handler.GetAsync(courseId, ct)).Match(detail => Ok(http, detail)))
            .WithName("GetCourse")
            .WithSummary("A course and its versions")
            .Produces<CourseDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        catalogue.MapPut("/courses/{courseId:guid}", async (Guid courseId, UpdateCourseRequest request, CourseHandler handler, HttpContext http, CancellationToken ct) =>
                (await handler.UpdateAsync(courseId, Versions.VersionEndpoints.ParseIfMatch(http.Request), request, ct))
                    .Match(detail => Ok(http, detail)))
            .WithValidation<UpdateCourseRequest>()
            .WithName("UpdateCourse")
            .WithSummary("Change a course's track, level, title or summary; send its ETag in If-Match")
            .Produces<CourseDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        catalogue.MapPost("/courses/{courseId:guid}/versions", async (Guid courseId, CourseHandler handler, HttpContext http, CancellationToken ct) =>
                (await handler.NewVersionAsync(courseId, ct)).Match(detail =>
                {
                    http.Response.Headers.ETag = $"\"{detail.RowVersion}\"";
                    return TypedResults.Created($"/api/v1/catalogue/versions/{detail.Id}", detail);
                }))
            .WithName("CreateCourseVersion")
            .WithSummary("Start a new draft from the newest published version")
            .Produces<CourseVersionDetail>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        catalogue.MapPost("/markdown-preview", (MarkdownPreviewRequest request, MarkdownRenderer markdown) =>
                TypedResults.Ok(new MarkdownPreviewResponse(markdown.Render(request.Markdown))))
            .WithValidation<MarkdownPreviewRequest>()
            .WithName("PreviewMarkdown")
            .WithSummary("Render reading Markdown exactly as learners will see it");
    }

    private static Microsoft.AspNetCore.Http.HttpResults.Ok<CourseDetail> Ok(HttpContext http, CourseDetail detail)
    {
        http.Response.Headers.ETag = $"\"{detail.RowVersion}\"";
        return TypedResults.Ok(detail);
    }
}
