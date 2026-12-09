using System.Globalization;
using System.Text;
using EnglishSchool.Modules.Media.Domain;
using EnglishSchool.Modules.Media.Infrastructure;
using EnglishSchool.SharedKernel.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Media.Features;

/// <summary>
/// A minimal TUS 1.0 server (creation + core: POST, HEAD, PATCH) used only when <c>Media:Provider</c> is Local, so
/// the admin UI uploads the same way it will to Bunny. Files go to disk; nothing here runs in production.
/// </summary>
internal static class LocalUploadEndpoints
{
    private const string TusVersion = "1.0.0";
    private const long MaxUploadBytes = 5L * 1024 * 1024 * 1024;

    public static void MapLocalUploadEndpoints(this IEndpointRouteBuilder media)
    {
        var uploads = media.MapGroup("/local-uploads").RequireAuthorization(AuthPolicies.Admin).ExcludeFromDescription();

        uploads.MapPost("/", async (HttpContext http, MediaModuleDbContext db, IOptions<MediaOptions> options, CancellationToken ct) =>
        {
            if (!long.TryParse(http.Request.Headers["Upload-Length"], NumberStyles.None, CultureInfo.InvariantCulture, out var length)
                || length is <= 0 or > MaxUploadBytes)
            {
                return Results.BadRequest();
            }

            if (ReadMetadata(http.Request.Headers["Upload-Metadata"]).GetValueOrDefault("videoId") is not { } raw
                || !Guid.TryParse(raw, out var videoId)
                || await FindUploadingAsync(db, videoId, ct) is null)
            {
                return Results.NotFound();
            }

            var paths = Paths(options.Value, videoId);
            Directory.CreateDirectory(Path.GetDirectoryName(paths.Data)!);
            await File.WriteAllBytesAsync(paths.Data, [], ct);
            await File.WriteAllTextAsync(paths.Length, length.ToString(CultureInfo.InvariantCulture), ct);

            http.Response.Headers["Tus-Resumable"] = TusVersion;
            http.Response.Headers.Location = $"{LocalVideoHost.UploadPath}/{videoId}";
            return Results.StatusCode(StatusCodes.Status201Created);
        });

        uploads.MapMethods("/{videoId:guid}", [HttpMethods.Head], async (Guid videoId, HttpContext http, IOptions<MediaOptions> options) =>
        {
            var paths = Paths(options.Value, videoId);
            if (!File.Exists(paths.Data))
            {
                return Results.NotFound();
            }

            http.Response.Headers["Tus-Resumable"] = TusVersion;
            http.Response.Headers["Upload-Offset"] = new FileInfo(paths.Data).Length.ToString(CultureInfo.InvariantCulture);
            http.Response.Headers["Upload-Length"] = await File.ReadAllTextAsync(paths.Length);
            http.Response.Headers.CacheControl = "no-store";
            return Results.Ok();
        });

        uploads.MapPatch("/{videoId:guid}", async (
            Guid videoId,
            HttpContext http,
            MediaModuleDbContext db,
            WebhookInbox inbox,
            IOptions<MediaOptions> options,
            CancellationToken ct) =>
        {
            var paths = Paths(options.Value, videoId);
            if (!File.Exists(paths.Data) || await FindUploadingAsync(db, videoId, ct) is null)
            {
                return Results.NotFound();
            }

            if (http.Request.ContentType != "application/offset+octet-stream")
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var length = long.Parse(await File.ReadAllTextAsync(paths.Length, ct), CultureInfo.InvariantCulture);
            var offset = new FileInfo(paths.Data).Length;
            if (!long.TryParse(http.Request.Headers["Upload-Offset"], NumberStyles.None, CultureInfo.InvariantCulture, out var claimed)
                || claimed != offset)
            {
                return Results.Conflict();
            }

            await using (var file = new FileStream(paths.Data, FileMode.Append, FileAccess.Write))
            {
                await http.Request.Body.CopyToAsync(file, ct);
            }

            offset = new FileInfo(paths.Data).Length;
            if (offset > length)
            {
                return Results.BadRequest();
            }

            if (offset == length)
            {
                // Same path as a Bunny webhook, after a short pretend encode.
                await inbox.StoreAsync(LocalVideoHost.ProviderName, $"{videoId}:ready",
                    LocalVideoHost.ReadyPayload(videoId.ToString()),
                    TimeSpan.FromSeconds(options.Value.LocalEncodingSeconds), ct);
            }

            http.Response.Headers["Tus-Resumable"] = TusVersion;
            http.Response.Headers["Upload-Offset"] = offset.ToString(CultureInfo.InvariantCulture);
            return Results.NoContent();
        });
    }

    private static Task<Video?> FindUploadingAsync(MediaModuleDbContext db, Guid videoId, CancellationToken ct) =>
        db.Videos.AsNoTracking().SingleOrDefaultAsync(
            v => v.Id == videoId && v.Provider == LocalVideoHost.ProviderName && v.Status == VideoStatus.Uploading, ct);

    private static (string Data, string Length) Paths(MediaOptions options, Guid videoId)
    {
        var root = options.LocalStoragePath ?? Path.Combine(Path.GetTempPath(), "englishschool-media");
        return (Path.Combine(root, $"{videoId}.bin"), Path.Combine(root, $"{videoId}.length"));
    }

    /// <summary>TUS metadata: comma-separated "key base64value" pairs.</summary>
    internal static Dictionary<string, string> ReadMetadata(string? header)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in (header ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = pair.Split(' ', 2);
            try
            {
                result[parts[0]] = parts.Length == 2 ? Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])) : "";
            }
            catch (FormatException)
            {
                // ignore a malformed pair
            }
        }

        return result;
    }
}
