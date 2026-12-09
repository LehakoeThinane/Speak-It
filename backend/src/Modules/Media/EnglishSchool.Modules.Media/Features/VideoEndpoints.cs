using EnglishSchool.Modules.Media.Domain;
using EnglishSchool.Modules.Media.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Persistence;
using EnglishSchool.SharedKernel.Results;
using EnglishSchool.SharedKernel.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Media.Features;

/// <summary>A new video. The title is shown in the host's dashboard and the admin builder.</summary>
public sealed record CreateVideoRequest(string Title);

/// <summary>The new video and how to upload its file straight to the host.</summary>
public sealed record CreateVideoResponse(VideoDto Video, VideoUploadTicket Upload);

/// <summary><see cref="Status"/> is Uploading, Encoding, Ready or Failed.</summary>
public sealed record VideoDto(Guid Id, string Title, string Status, int? DurationSeconds, DateTimeOffset CreatedAt);

internal sealed class CreateVideoRequestValidator : AbstractValidator<CreateVideoRequest>
{
    public CreateVideoRequestValidator() =>
        RuleFor(r => r.Title).NotEmpty().WithErrorCode("media.title_required")
            .MaximumLength(Video.TitleMaxLength).WithErrorCode("media.title_too_long");
}

internal static class MediaErrors
{
    public static readonly Error VideoNotFound = Error.NotFound("media.video_not_found", "No such video.");
}

internal static class VideoEndpoints
{
    public static void MapVideoEndpoints(this IEndpointRouteBuilder media)
    {
        var videos = media.MapGroup("/videos").RequireAuthorization(AuthPolicies.Admin);

        videos.MapPost("/", async (
                CreateVideoRequest request,
                IVideoHost host,
                MediaModuleDbContext db,
                ICurrentAccount caller,
                TimeProvider timeProvider,
                CancellationToken ct) =>
            {
                var userId = caller.UserId ?? throw new InvalidOperationException("Needs a signed-in user.");
                var videoId = Guid.CreateVersion7();
                var ticket = await host.CreateUploadAsync(videoId, request.Title.Trim(), ct);
                var now = timeProvider.GetUtcNow();
                var video = Video.Create(videoId, host.Name, ticket.ProviderVideoId, request.Title, userId, now);
                db.Videos.Add(video);
                db.AuditLog.Add(AuditEntry.Create(userId, "media.video_created", "video", video.Id, new { host.Name }, now));
                await db.SaveChangesAsync(ct);
                return TypedResults.Created($"/api/v1/media/videos/{video.Id}", new CreateVideoResponse(ToDto(video), ticket));
            })
            .WithValidation<CreateVideoRequest>()
            .WithName("CreateVideo")
            .WithSummary("Create a video and get a short-lived permission to upload it")
            .Produces<CreateVideoResponse>(StatusCodes.Status201Created);

        videos.MapGet("/{videoId:guid}", async (Guid videoId, MediaModuleDbContext db, CancellationToken ct) =>
                await db.Videos.AsNoTracking().SingleOrDefaultAsync(v => v.Id == videoId, ct) is { } video
                    ? Results.Ok(ToDto(video))
                    : MediaErrors.VideoNotFound.ToProblem())
            .WithName("GetVideo")
            .WithSummary("A video's encoding status")
            .Produces<VideoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Bunny calls this; it is signed, not signed in. Verify → store → 200 → process in a job.
        media.MapPost("/webhooks/bunny", async (
                HttpRequest http,
                IOptions<MediaOptions> options,
                IEnumerable<IWebhookReader> readers,
                WebhookInbox inbox,
                CancellationToken ct) =>
            {
                if (!options.Value.UsesBunny)
                {
                    return Results.NotFound();
                }

                if (http.ContentLength is > MaxWebhookBytes)
                {
                    return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
                }

                using var reader = new StreamReader(http.Body);
                var body = await reader.ReadToEndAsync(ct);
                var bunny = readers.Single(r => r.Provider == BunnyVideoHost.ProviderName);
                if (!bunny.IsAuthentic(body, http.Headers))
                {
                    return Results.Unauthorized();
                }

                if (bunny.Read(body) is not { } notice)
                {
                    return Results.BadRequest();
                }

                await inbox.StoreAsync(bunny.Provider, notice.Reference, body, TimeSpan.Zero, ct); // a repeat is fine
                return Results.Ok();
            })
            .AllowAnonymous()
            .DisableAntiforgery()
            .ExcludeFromDescription();
    }

    private const long MaxWebhookBytes = 64 * 1024;

    private static VideoDto ToDto(Video v) => new(v.Id, v.Title, v.Status.ToString(), v.DurationSeconds, v.CreatedAt);
}
