using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Net.Http.Headers;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>
/// Serves the built Vue app from <c>wwwroot</c> (ADR 0005). Hashed files under <c>/assets</c> are cached for a year;
/// everything else (notably <c>index.html</c>) is revalidated on every load so deploys show up at once.
/// </summary>
internal static class Spa
{
    private const string Immutable = "public, max-age=31536000, immutable";
    private const string NoCache = "no-cache";

    public static IApplicationBuilder UseSpaStaticFiles(this IApplicationBuilder app) =>
        app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = SetCacheHeaders });

    public static IEndpointRouteBuilder MapSpaFallback(this IEndpointRouteBuilder app)
    {
        // Unknown API routes are a 404 Problem Details, never the SPA's index.html.
        app.MapFallback("/api/{**path}", () => TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Not found.",
            extensions: new Dictionary<string, object?> { ["code"] = "api.not_found" }));

        app.MapFallbackToFile("index.html", new StaticFileOptions { OnPrepareResponse = SetCacheHeaders });
        return app;
    }

    private static void SetCacheHeaders(StaticFileResponseContext context)
    {
        var isHashedAsset = context.Context.Request.Path.StartsWithSegments("/assets", StringComparison.OrdinalIgnoreCase);
        context.Context.Response.Headers[HeaderNames.CacheControl] = isHashedAsset ? Immutable : NoCache;
    }
}
