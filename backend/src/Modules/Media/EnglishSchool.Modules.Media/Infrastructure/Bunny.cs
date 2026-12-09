using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Media.Infrastructure;

/// <summary>
/// Bunny Stream. Creating a video and reading its state use the library API key (server side only). Uploads use a
/// per-video TUS signature: SHA-256 of library ID + API key + expiry + video ID, so the key never reaches the browser.
/// </summary>
internal sealed class BunnyVideoHost(HttpClient http, IOptions<MediaOptions> options, TimeProvider timeProvider) : IVideoHost
{
    public const string ProviderName = "bunny";

    private BunnyOptions Bunny => options.Value.Bunny;

    public string Name => ProviderName;

    public async Task<VideoUploadTicket> CreateUploadAsync(Guid videoId, string title, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"library/{Bunny.LibraryId}/videos")
        {
            Content = JsonContent.Create(new { title }),
        };
        request.Headers.Add("AccessKey", Bunny.ApiKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<BunnyVideo>(cancellationToken)
            ?? throw new InvalidOperationException("Bunny returned no video.");

        var expires = timeProvider.GetUtcNow().AddMinutes(options.Value.UploadWindowMinutes);
        var expiresUnix = expires.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        return new VideoUploadTicket(
            Bunny.TusEndpoint.ToString(),
            new Dictionary<string, string>
            {
                ["AuthorizationSignature"] = UploadSignature(Bunny.LibraryId, Bunny.ApiKey, expiresUnix, created.Guid),
                ["AuthorizationExpire"] = expiresUnix,
                ["VideoId"] = created.Guid,
                ["LibraryId"] = Bunny.LibraryId,
            },
            new Dictionary<string, string> { ["filetype"] = "video/*", ["title"] = title },
            expires,
            created.Guid);
    }

    public async Task<HostVideoState> GetStateAsync(string providerVideoId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"library/{Bunny.LibraryId}/videos/{providerVideoId}");
        request.Headers.Add("AccessKey", Bunny.ApiKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var video = await response.Content.ReadFromJsonAsync<BunnyVideo>(cancellationToken)
            ?? throw new InvalidOperationException("Bunny returned no video.");
        var status = BunnyWebhookReader.Map(video.Status) ?? HostVideoStatus.Encoding;
        return new HostVideoState(status, video.Length > 0 ? video.Length : null);
    }

    /// <summary>Bunny's TUS upload signature, lower-case hex.</summary>
    internal static string UploadSignature(string libraryId, string apiKey, string expiresUnix, string videoId) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(libraryId + apiKey + expiresUnix + videoId)));

    private sealed record BunnyVideo(
        [property: JsonPropertyName("guid")] string Guid,
        [property: JsonPropertyName("status")] int Status,
        [property: JsonPropertyName("length")] int Length);
}

/// <summary>
/// Bunny Stream webhooks: <c>{"VideoLibraryId":1,"VideoGuid":"…","Status":3}</c>, signed with HMAC-SHA256 of the raw
/// body in <c>X-BunnyStream-Signature</c> (hex). Bunny sends no event ID, so the reference is video + status.
/// </summary>
internal sealed class BunnyWebhookReader(IOptions<MediaOptions> options) : IWebhookReader
{
    public const string SignatureHeader = "X-BunnyStream-Signature";

    public string Provider => BunnyVideoHost.ProviderName;

    public bool IsAuthentic(string body, IHeaderDictionary headers)
    {
        var secret = options.Value.Bunny.WebhookSecret;
        var given = headers[SignatureHeader].ToString();
        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(given))
        {
            return false;
        }

        var expected = Sign(body, secret);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(given.Trim().ToLowerInvariant()));
    }

    public WebhookNotice? Read(string body)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<Payload>(body);
            if (payload is null || string.IsNullOrWhiteSpace(payload.VideoGuid) || payload.Status is null)
            {
                return null;
            }

            return new WebhookNotice(payload.VideoGuid, $"{payload.VideoGuid}:{payload.Status}", Map(payload.Status.Value));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static string Sign(string body, string secret) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));

    /// <summary>Bunny status codes: 0 queued, 1 processing, 2 encoding, 3 finished, 4 resolution finished, 5 failed.
    /// Others (uploads, captions, titles) don't change our status.</summary>
    internal static HostVideoStatus? Map(int status) => status switch
    {
        0 or 1 or 2 => HostVideoStatus.Encoding,
        3 => HostVideoStatus.Ready,
        5 or 8 => HostVideoStatus.Failed,
        _ => null,
    };

    private sealed record Payload(int? VideoLibraryId, string? VideoGuid, int? Status);
}
