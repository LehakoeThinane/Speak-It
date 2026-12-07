using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ResetChildPin;

internal static class ResetChildPinEndpoint
{
    /// <summary><c>PUT /api/v1/learners/{id}/pin</c>: 204; 404 if not your child; 403 for adult accounts; 400 bad PIN.</summary>
    public static RouteHandlerBuilder MapResetChildPin(this IEndpointRouteBuilder learners) =>
        learners.MapPut("/{id:guid}/pin", async (Guid id, ResetChildPinCommand command, ResetChildPinHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, command, ct)).Match(TypedResults.NoContent))
            .WithValidation<ResetChildPinCommand>()
            .WithName("ResetChildPin")
            .WithSummary("A guardian sets a new PIN for their child")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(p => p.RequireRole(Roles.AccountHolder))
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
