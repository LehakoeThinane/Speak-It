using EnglishSchool.Modules.Media.Contracts;
using EnglishSchool.Modules.Media.Domain;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EnglishSchool.Modules.Media.Infrastructure;

/// <summary>
/// Stores webhook notices and processes them in a Hangfire job (verify → store → 200 → process). Storing is
/// idempotent through the unique (provider, reference) index; processing is idempotent through
/// <see cref="WebhookEvent.ProcessedAt"/> and the video's own safe transitions.
/// </summary>
internal sealed partial class WebhookInbox(
    MediaModuleDbContext db,
    IBackgroundJobClient jobs,
    TimeProvider timeProvider)
{
    /// <summary>Returns false if this exact notice was already stored (a repeat).</summary>
    public async Task<bool> StoreAsync(string provider, string reference, string payload, TimeSpan delay, CancellationToken ct)
    {
        var received = WebhookEvent.Receive(provider, reference, payload, timeProvider.GetUtcNow());
        db.WebhookEvents.Add(received);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }

        if (delay > TimeSpan.Zero)
        {
            jobs.Schedule<WebhookProcessor>(p => p.ProcessAsync(received.Id, CancellationToken.None), delay);
        }
        else
        {
            jobs.Enqueue<WebhookProcessor>(p => p.ProcessAsync(received.Id, CancellationToken.None));
        }

        return true;
    }
}

/// <summary>The background job that applies one stored notice to its video.</summary>
internal sealed partial class WebhookProcessor(
    MediaModuleDbContext db,
    IEnumerable<IWebhookReader> readers,
    IVideoHost host,
    TimeProvider timeProvider,
    ILogger<WebhookProcessor> logger)
{
    [AutomaticRetry(Attempts = 10)]
    public async Task ProcessAsync(Guid webhookEventId, CancellationToken cancellationToken)
    {
        var received = await db.WebhookEvents.SingleOrDefaultAsync(e => e.Id == webhookEventId, cancellationToken);
        if (received is null || received.ProcessedAt is not null)
        {
            return; // unknown or already done: a repeat is harmless
        }

        var now = timeProvider.GetUtcNow();
        var notice = readers.Single(r => r.Provider == received.Provider).Read(received.Payload);
        if (notice?.Status is { } status)
        {
            var video = await db.Videos.SingleOrDefaultAsync(
                v => v.Provider == received.Provider && v.ProviderVideoId == notice.ProviderVideoId, cancellationToken);

            if (video is null)
            {
                LogUnknownVideo(logger, received.Provider, notice.ProviderVideoId);
            }
            else
            {
                await ApplyAsync(video, status, now, cancellationToken);
            }
        }

        received.MarkProcessed(now);
        await db.SaveChangesAsync(cancellationToken); // VideoReady/VideoFailed go to the outbox in this save
    }

    private async Task ApplyAsync(Video video, HostVideoStatus status, DateTimeOffset now, CancellationToken ct)
    {
        switch (status)
        {
            case HostVideoStatus.Encoding:
                video.MarkEncoding(now);
                break;
            case HostVideoStatus.Ready when video.Status != VideoStatus.Ready:
                // The notice carries no duration, so ask the host (also confirms it really is ready).
                var state = await host.GetStateAsync(video.ProviderVideoId, ct);
                if (state.Status == HostVideoStatus.Ready)
                {
                    video.MarkReady(state.DurationSeconds, now);
                }

                break;
            case HostVideoStatus.Failed when video.Status != VideoStatus.Ready:
                video.MarkFailed(now);
                break;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook from {Provider} names unknown video {ProviderVideoId}; ignored")]
    private static partial void LogUnknownVideo(ILogger logger, string provider, string providerVideoId);
}

/// <summary>Media's public contract.</summary>
internal sealed class MediaModuleApi(MediaModuleDbContext db) : IMediaModule
{
    public async Task<IReadOnlyDictionary<Guid, VideoInfo>> GetVideosAsync(
        IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken)
    {
        if (videoIds.Count == 0)
        {
            return new Dictionary<Guid, VideoInfo>();
        }

        return await db.Videos.AsNoTracking()
            .Where(v => videoIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => new VideoInfo(v.Id, v.Status.ToString(), v.DurationSeconds), cancellationToken);
    }
}
