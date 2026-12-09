using EnglishSchool.Modules.Media.Contracts;
using EnglishSchool.SharedKernel.Domain;

namespace EnglishSchool.Modules.Media.Domain;

public enum VideoStatus
{
    /// <summary>Record created; the browser is uploading straight to the host.</summary>
    Uploading,

    /// <summary>The host has the file and is encoding it.</summary>
    Encoding,

    Ready,

    Failed,
}

/// <summary>
/// One video at the video host (Bunny Stream, or the local fake). Status only moves forward from webhooks, and
/// webhooks can arrive late, twice or out of order, so every transition is safe to repeat: Ready is final unless the
/// host later reports a failure (a re-encode), and a late "encoding" never undoes "ready".
/// </summary>
public sealed class Video : AggregateRoot
{
    public const int TitleMaxLength = 200;

    private Video()
    {
    }

    /// <summary>"bunny" or "local".</summary>
    public string Provider { get; private set; } = string.Empty;

    /// <summary>The host's own ID, set once the host has created the video.</summary>
    public string ProviderVideoId { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public VideoStatus Status { get; private set; }

    public int? DurationSeconds { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Video Create(Guid id, string provider, string providerVideoId, string title, Guid userId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerVideoId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return new Video
        {
            Id = id,
            Provider = provider,
            ProviderVideoId = providerVideoId,
            Title = title.Trim(),
            Status = VideoStatus.Uploading,
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Returns false when nothing changed (a repeat or a late, stale report).</summary>
    public bool MarkEncoding(DateTimeOffset now)
    {
        if (Status != VideoStatus.Uploading)
        {
            return false;
        }

        Status = VideoStatus.Encoding;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Raises <see cref="VideoReady"/> the first time only.</summary>
    public bool MarkReady(int? durationSeconds, DateTimeOffset now)
    {
        if (Status == VideoStatus.Ready)
        {
            return false;
        }

        Status = VideoStatus.Ready;
        DurationSeconds = durationSeconds;
        UpdatedAt = now;
        Raise(new VideoReady(Guid.CreateVersion7(), now, Id, durationSeconds));
        return true;
    }

    /// <summary>Raises <see cref="VideoFailed"/> the first time only.</summary>
    public bool MarkFailed(DateTimeOffset now)
    {
        if (Status == VideoStatus.Failed)
        {
            return false;
        }

        Status = VideoStatus.Failed;
        UpdatedAt = now;
        Raise(new VideoFailed(Guid.CreateVersion7(), now, Id));
        return true;
    }
}

/// <summary>
/// A webhook call as received, stored before it is processed (CLAUDE.md webhook rule). The unique
/// (provider, reference) pair makes repeats harmless: a second copy is acknowledged and dropped.
/// </summary>
public sealed class WebhookEvent
{
    private WebhookEvent()
    {
    }

    public Guid Id { get; private set; }

    public string Provider { get; private set; } = string.Empty;

    /// <summary>What makes this call unique at the provider, e.g. "{videoGuid}:{status}".</summary>
    public string Reference { get; private set; } = string.Empty;

    public string Payload { get; private set; } = "{}";

    public DateTimeOffset ReceivedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public static WebhookEvent Receive(string provider, string reference, string payload, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Provider = provider,
        Reference = reference,
        Payload = payload,
        ReceivedAt = now,
    };

    public void MarkProcessed(DateTimeOffset now) => ProcessedAt = now;
}
