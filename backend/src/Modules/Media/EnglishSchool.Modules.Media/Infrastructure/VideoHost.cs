using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace EnglishSchool.Modules.Media.Infrastructure;

/// <summary>
/// The video host behind Media (D8). Bunny Stream in real environments; <see cref="LocalVideoHost"/> in development
/// and tests, so Stage 2 needs no account. The browser uploads straight to the host with TUS; the API never
/// streams video.
/// </summary>
internal interface IVideoHost
{
    /// <summary>"bunny" or "local"; stored on each video and used as the webhook provider name.</summary>
    string Name { get; }

    /// <summary>Creates the video at the host and a short-lived permission to upload its file.</summary>
    Task<VideoUploadTicket> CreateUploadAsync(Guid videoId, string title, CancellationToken cancellationToken);

    /// <summary>The host's current view of a video, read when a webhook says encoding finished.</summary>
    Task<HostVideoState> GetStateAsync(string providerVideoId, CancellationToken cancellationToken);
}

/// <summary>
/// Everything the browser needs for a TUS upload: where to send it, the headers to add (signature and expiry for
/// Bunny), and the TUS metadata.
/// </summary>
public sealed record VideoUploadTicket(
    string Endpoint,
    IReadOnlyDictionary<string, string> Headers,
    IReadOnlyDictionary<string, string> Metadata,
    DateTimeOffset ExpiresAt,
    string ProviderVideoId);

internal enum HostVideoStatus
{
    Encoding,
    Ready,
    Failed,
}

internal sealed record HostVideoState(HostVideoStatus Status, int? DurationSeconds);

/// <summary>What a webhook call means, once its signature is checked.</summary>
internal sealed record WebhookNotice(string ProviderVideoId, string Reference, HostVideoStatus? Status);

/// <summary>Settings under <c>Media</c>.</summary>
public sealed class MediaOptions : IValidatableObject
{
    public const string Section = "Media";

    /// <summary>"Local" (default; development and tests) or "Bunny".</summary>
    public string Provider { get; set; } = "Local";

    public BunnyOptions Bunny { get; set; } = new();

    /// <summary>How long an upload signature stays valid.</summary>
    [Range(5, 24 * 60)]
    public int UploadWindowMinutes { get; set; } = 60;

    /// <summary>Where the local fake stores uploaded files (default: a folder under the temp directory).</summary>
    public string? LocalStoragePath { get; set; }

    /// <summary>How long the local fake "encodes" before reporting ready.</summary>
    [Range(0, 600)]
    public int LocalEncodingSeconds { get; set; } = 3;

    public bool UsesBunny => string.Equals(Provider, "Bunny", StringComparison.OrdinalIgnoreCase);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!UsesBunny && !string.Equals(Provider, "Local", StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult("Media:Provider must be Local or Bunny.", [nameof(Provider)]);
        }

        if (UsesBunny && (string.IsNullOrWhiteSpace(Bunny.LibraryId) || string.IsNullOrWhiteSpace(Bunny.ApiKey)
            || string.IsNullOrWhiteSpace(Bunny.WebhookSecret)))
        {
            yield return new ValidationResult(
                "Media:Bunny:LibraryId, ApiKey and WebhookSecret are required when Media:Provider is Bunny.",
                [nameof(Bunny)]);
        }
    }
}

/// <summary>Bunny Stream settings. Keys come from user-secrets locally and Key Vault in Azure, never appsettings.</summary>
public sealed class BunnyOptions
{
    public string LibraryId { get; set; } = string.Empty;

    /// <summary>The library's API key: creates videos and signs uploads. Secret.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Secret used to check webhook signatures. Secret.</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    public Uri ApiBaseUrl { get; set; } = new("https://video.bunnycdn.com/");

    public Uri TusEndpoint { get; set; } = new("https://video.bunnycdn.com/tusupload");
}

/// <summary>Checks a webhook's signature and reads it. Kept apart from <see cref="IVideoHost"/> so it is easy to test.</summary>
internal interface IWebhookReader
{
    string Provider { get; }

    bool IsAuthentic(string body, IHeaderDictionary headers);

    /// <summary>Null when the body isn't a notice we understand.</summary>
    WebhookNotice? Read(string body);
}
