using EnglishSchool.SharedKernel.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.GetMe;

internal static class GetMeEndpoint
{
    /// <summary><c>GET /api/v1/me</c>: the signed-in user, their account, learners and roles. 401 when signed out.</summary>
    public static RouteHandlerBuilder MapGetMe(this IEndpointRouteBuilder api) =>
        api.MapGet("/me", async (HttpContext http, GetMeHandler handler, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await handler.HandleAsync(http.User, ct)).Match(me => TypedResults.Ok(me));
            })
            .WithName("GetMe")
            .WithTags("Session")
            .WithSummary("The current session")
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
}
