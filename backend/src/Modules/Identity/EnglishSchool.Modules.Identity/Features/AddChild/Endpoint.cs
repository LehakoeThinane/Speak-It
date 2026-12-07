using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.AddChild;

internal static class AddChildEndpoint
{
    /// <summary>
    /// <c>POST /api/v1/learners</c>: 201 with the learner ID; 403 for adult accounts; 409 username taken;
    /// 400 for invalid fields (including a trivial PIN or a birth year that makes the child an adult).
    /// </summary>
    public static RouteHandlerBuilder MapAddChild(this IEndpointRouteBuilder learners) =>
        learners.MapPost("/", async (AddChildCommand command, AddChildHandler handler, HttpContext http, CancellationToken ct) =>
                (await handler.HandleAsync(command, http.Connection.RemoteIpAddress, ct))
                    .Match(r => TypedResults.Created($"/api/v1/learners/{r.Id}", r)))
            .WithValidation<AddChildCommand>()
            .WithName("AddChild")
            .WithSummary("A guardian adds a child learner")
            .Produces<AddChildResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole(Roles.AccountHolder))
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
