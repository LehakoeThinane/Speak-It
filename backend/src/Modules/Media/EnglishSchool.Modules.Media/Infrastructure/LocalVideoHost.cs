using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace EnglishSchool.Modules.Media.Infrastructure;

/// <summary>
/// The development and test stand-in for Bunny (D8). Uploads go over TUS to this API (see
/// <see cref="Features.LocalUploadEndpoints"/>) and land on disk. When an upload completes, a "ready" notice is stored as
/// a webhook event and processed after a short delay, through exactly the same path as a real Bunny webhook.
/// </summary>
internal sealed class LocalVideoHost(TimeProvider timeProvider) : IVideoHost
{
    public const string ProviderName = "local";
    public const string UploadPath = "/api/v1/media/local-uploads";

    public string Name => ProviderName;

    public Task<VideoUploadTicket> CreateUploadAsync(Guid videoId, string title, CancellationToken cancellationToken) =>
        Task.FromResult(new VideoUploadTicket(
            UploadPath,
            new Dictionary<string, string>(),
            new Dictionary<string, string> { ["videoId"] = videoId.ToString(), ["title"] = title },
            timeProvider.GetUtcNow().AddHours(1),
            videoId.ToString()));

    public Task<HostVideoState> GetStateAsync(string providerVideoId, CancellationToken cancellationToken) =>
        Task.FromResult(new HostVideoState(HostVideoStatus.Ready, null));

    /// <summary>The stored "webhook" body for a finished local upload.</summary>
    public static string ReadyPayload(string providerVideoId) =>
        JsonSerializer.Serialize(new { videoId = providerVideoId, status = "ready" });
}

/// <summary>Reads the notices the local fake stores. They never arrive over HTTP, so there is no signature.</summary>
internal sealed class LocalWebhookReader : IWebhookReader
{
    public string Provider => LocalVideoHost.ProviderName;

    public bool IsAuthentic(string body, IHeaderDictionary headers) => false; // never accepted from outside

    public WebhookNotice? Read(string body)
    {
        using var document = JsonDocument.Parse(body);
        var videoId = document.RootElement.GetProperty("videoId").GetString();
        return videoId is null ? null : new WebhookNotice(videoId, $"{videoId}:ready", HostVideoStatus.Ready);
    }
}
