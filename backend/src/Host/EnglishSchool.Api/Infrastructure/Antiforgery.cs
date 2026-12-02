using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>Returned by <c>GET /api/v1/antiforgery</c>. Send <see cref="Token"/> in the <see cref="HeaderName"/> header.</summary>
internal sealed record AntiforgeryTokenResponse(string HeaderName, string Token);

internal static class AntiforgerySetup
{
    public const string HeaderName = "X-XSRF-TOKEN";

    public static IServiceCollection AddHostAntiforgery(this IServiceCollection services) =>
        services.AddAntiforgery(options =>
        {
            options.HeaderName = HeaderName;
            options.Cookie.Name = "es_xsrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

    /// <summary>
    /// <c>GET /api/v1/antiforgery</c>: sets the antiforgery cookie and returns the request token. Tokens are bound to the
    /// signed-in user, so the front end fetches a new one after signing in or out.
    /// </summary>
    public static IEndpointRouteBuilder MapAntiforgeryEndpoint(this IEndpointRouteBuilder api)
    {
        api.MapGet("/antiforgery", GetToken)
            .WithName("GetAntiforgeryToken")
            .WithTags("Security")
            .AllowAnonymous();
        return api;
    }

    private static Ok<AntiforgeryTokenResponse> GetToken(HttpContext http, IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(http);
        http.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(new AntiforgeryTokenResponse(tokens.HeaderName ?? HeaderName, tokens.RequestToken!));
    }
}

/// <summary>
/// Validates the antiforgery header on every POST, PUT, PATCH and DELETE under <c>/api/v1</c>. Minimal APIs only do
/// this automatically for form posts, and our API takes JSON. Endpoints that must accept unsigned calls (for example
/// payment webhooks, later) opt out with <c>.DisableAntiforgery()</c>.
/// </summary>
internal sealed class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        if (HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method) ||
            HttpMethods.IsOptions(http.Request.Method) || HttpMethods.IsTrace(http.Request.Method))
        {
            return await next(context);
        }

        if (http.GetEndpoint()?.Metadata.GetMetadata<IAntiforgeryMetadata>() is { RequiresValidation: false })
        {
            return await next(context);
        }

        try
        {
            await antiforgery.ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The security token is missing or invalid. Refresh the page and try again.",
                extensions: new Dictionary<string, object?> { ["code"] = "antiforgery.invalid" });
        }

        return await next(context);
    }
}
