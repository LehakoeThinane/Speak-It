using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.Modules.Media.Contracts;

/// <summary>What other modules may ask Media. Catalogue uses it to check videos are ready before review.</summary>
public interface IMediaModule
{
    /// <summary>The known videos among <paramref name="videoIds"/>, by ID. Unknown IDs are left out.</summary>
    Task<IReadOnlyDictionary<Guid, VideoInfo>> GetVideosAsync(
        IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken);
}

/// <summary><see cref="Status"/> is "Uploading", "Encoding", "Ready" or "Failed".</summary>
public sealed record VideoInfo(Guid Id, string Status, int? DurationSeconds)
{
    public bool IsReady => Status == "Ready";
}

/// <summary>A video finished encoding and can be played.</summary>
public sealed record VideoReady(Guid EventId, DateTimeOffset OccurredAt, Guid VideoId, int? DurationSeconds)
    : IIntegrationEvent;

/// <summary>The video host could not encode a video; it must be uploaded again.</summary>
public sealed record VideoFailed(Guid EventId, DateTimeOffset OccurredAt, Guid VideoId) : IIntegrationEvent;
