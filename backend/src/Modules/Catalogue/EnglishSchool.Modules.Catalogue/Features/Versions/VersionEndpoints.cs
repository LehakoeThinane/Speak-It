using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Features.Shared;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.Modules.Media.Contracts;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Results;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Catalogue.Features.Versions;

/// <summary>
/// Reading and changing one course version. Every change needs <c>If-Match</c> with the version's ETag and answers
/// with the whole updated version and its new ETag, so the builder never works from a stale copy.
/// </summary>
internal static class VersionEndpoints
{
    public static void MapVersionEndpoints(this IEndpointRouteBuilder catalogue)
    {
        var versions = catalogue.MapGroup("/versions/{versionId:guid}");

        versions.MapGet("/", async (Guid versionId, CatalogueModuleDbContext db, IMediaModule media, HttpContext http, CancellationToken ct) =>
                await VersionWriter.LoadAsync(db, versionId, ct) is { } version
                    ? (IResult)Ok(http, version.ToDetail(await VersionWriter.ReadyVideosAsync(media, version, ct)))
                    : CatalogueErrors.VersionNotFound.ToProblem())
            .WithName("GetCourseVersion")
            .WithSummary("A version with its whole outline")
            .Produces<CourseVersionDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // ---- Modules ----

        versions.MapPost("/modules", (Guid versionId, ModuleRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.module_added",
                    (v, now, _, _) => v.AddModule(request.Title, request.Week, now), null, ct))
            .WithValidation<ModuleRequest>()
            .Describe("AddModule", "Add a module at the end");

        versions.MapPut("/modules/{moduleId:guid}", (Guid versionId, Guid moduleId, ModuleRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.module_updated",
                    (v, now, _, _) => v.UpdateModule(moduleId, request.Title, request.Week, now), new { moduleId }, ct))
            .WithValidation<ModuleRequest>()
            .Describe("UpdateModule", "Rename a module or change its week");

        versions.MapDelete("/modules/{moduleId:guid}", (Guid versionId, Guid moduleId, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.module_removed",
                    (v, now, _, _) => v.RemoveModule(moduleId, now), new { moduleId }, ct))
            .Describe("RemoveModule", "Remove a module and its items");

        versions.MapPut("/modules/order", (Guid versionId, OrderRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.modules_reordered",
                    (v, now, _, _) => v.ReorderModules(request.Ids, now), null, ct))
            .WithValidation<OrderRequest>()
            .Describe("ReorderModules", "Set the order of all modules");

        // ---- Items ----

        versions.MapPost("/modules/{moduleId:guid}/items", (Guid versionId, Guid moduleId, AddItemRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.item_added",
                    (v, now, _, _) => v.AddItem(moduleId, Enum.Parse<LessonItemType>(request.Type), request.ToDetails(), now),
                    new { moduleId, request.Type }, ct))
            .WithValidation<AddItemRequest>()
            .Describe("AddItem", "Add an item at the end of a module");

        versions.MapPut("/items/{itemId:guid}", (Guid versionId, Guid itemId, UpdateItemRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.item_updated",
                    (v, now, _, _) => v.UpdateItem(itemId, request.ToDetails(), now), new { itemId }, ct))
            .WithValidation<UpdateItemRequest>()
            .Describe("UpdateItem", "Change an item");

        versions.MapDelete("/items/{itemId:guid}", (Guid versionId, Guid itemId, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.item_removed",
                    (v, now, _, _) => v.RemoveItem(itemId, now), new { itemId }, ct))
            .Describe("RemoveItem", "Remove an item");

        versions.MapPut("/modules/{moduleId:guid}/items/order", (Guid versionId, Guid moduleId, OrderRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.items_reordered",
                    (v, now, _, _) => v.ReorderItems(moduleId, request.Ids, now), new { moduleId }, ct))
            .WithValidation<OrderRequest>()
            .Describe("ReorderItems", "Set the order of all items in a module");

        versions.MapPost("/items/{itemId:guid}/move", (Guid versionId, Guid itemId, MoveItemRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.item_moved",
                    (v, now, _, _) => v.MoveItem(itemId, request.ToModuleId, request.Index, now),
                    new { itemId, request.ToModuleId, request.Index }, ct))
            .WithValidation<MoveItemRequest>()
            .Describe("MoveItem", "Move an item to a module and position");

        // ---- Workflow ----

        versions.MapPost("/submit", (Guid versionId, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.version_submitted",
                    (v, now, user, ready) => v.Submit(user, now, ready), null, ct))
            .Describe("SubmitCourseVersion", "Send a draft for review");

        versions.MapPost("/return", (Guid versionId, ReturnRequest request, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.version_returned",
                    (v, now, user, _) => v.Return(user, request.Comment, now), null, ct))
            .WithValidation<ReturnRequest>()
            .Describe("ReturnCourseVersion", "Send a version in review back to draft");

        versions.MapPost("/publish", (Guid versionId, VersionWriter writer, MarkdownRenderer markdown, IOptions<CatalogueModuleOptions> options, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.version_published",
                    (v, now, user, _) => v.Publish(user, options.Value.RequireSecondReviewer, markdown.Render, now),
                    new { options.Value.RequireSecondReviewer }, ct))
            .Describe("PublishCourseVersion", "Publish a version in review; it becomes immutable");

        versions.MapPost("/retire", (Guid versionId, VersionWriter writer, HttpContext http, CancellationToken ct) =>
                Change(writer, http, versionId, "catalogue.version_retired",
                    (v, now, _, _) => v.Retire(now), null, ct))
            .Describe("RetireCourseVersion", "Take a published version off sale");
    }

    private static async Task<IResult> Change(
        VersionWriter writer,
        HttpContext http,
        Guid versionId,
        string action,
        Func<CourseVersion, DateTimeOffset, Guid, IReadOnlySet<Guid>, Result> change,
        object? details,
        CancellationToken ct) =>
        (await writer.ChangeAsync(versionId, ParseIfMatch(http.Request), action, change, details, ct))
            .Match(detail => Ok(http, detail));

    private static Microsoft.AspNetCore.Http.HttpResults.Ok<CourseVersionDetail> Ok(HttpContext http, CourseVersionDetail detail)
    {
        http.Response.Headers.ETag = $"\"{detail.RowVersion}\"";
        return TypedResults.Ok(detail);
    }

    /// <summary>Reads <c>If-Match: "123"</c> (a weak <c>W/</c> prefix is accepted too).</summary>
    internal static uint? ParseIfMatch(HttpRequest request)
    {
        var value = request.Headers.IfMatch.ToString().Trim();
        if (value.StartsWith("W/", StringComparison.Ordinal))
        {
            value = value[2..];
        }

        return uint.TryParse(value.Trim('"'), out var parsed) ? parsed : null;
    }

    private static RouteHandlerBuilder Describe(this RouteHandlerBuilder builder, string name, string summary) =>
        builder
            .WithName(name)
            .WithSummary(summary)
            .Produces<CourseVersionDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}
