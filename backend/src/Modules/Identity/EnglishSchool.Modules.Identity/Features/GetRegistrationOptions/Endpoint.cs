using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.GetRegistrationOptions;

internal static class GetRegistrationOptionsEndpoint
{
    /// <summary><c>GET /api/v1/auth/registration-options</c>: policy version and open countries. Cacheable for an hour.</summary>
    public static RouteHandlerBuilder MapGetRegistrationOptions(this IEndpointRouteBuilder auth) =>
        auth.MapGet("/registration-options", async (GetRegistrationOptionsHandler handler, HttpContext http, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "public, max-age=3600";
                return TypedResults.Ok(await handler.HandleAsync(ct));
            })
            .WithName("GetRegistrationOptions")
            .WithSummary("Countries open for sign-up and the privacy policy version to accept")
            .Produces<RegistrationOptionsResponse>()
            .AllowAnonymous();
}
