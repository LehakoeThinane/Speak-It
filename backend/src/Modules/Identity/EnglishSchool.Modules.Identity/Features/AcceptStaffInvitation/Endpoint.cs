using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.AcceptStaffInvitation;

internal static class AcceptStaffInvitationEndpoint
{
    /// <summary><c>POST /api/v1/auth/accept-invitation</c>: 204; 400 for a bad link or a weak password.</summary>
    public static RouteHandlerBuilder MapAcceptStaffInvitation(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/accept-invitation", async (AcceptStaffInvitationCommand command, AcceptStaffInvitationHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(TypedResults.NoContent))
            .WithValidation<AcceptStaffInvitationCommand>()
            .WithName("AcceptStaffInvitation")
            .WithSummary("Set a password from a staff invitation")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
