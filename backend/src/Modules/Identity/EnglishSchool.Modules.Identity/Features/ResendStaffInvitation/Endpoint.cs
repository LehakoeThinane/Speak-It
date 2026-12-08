using EnglishSchool.SharedKernel.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ResendStaffInvitation;

internal static class ResendStaffInvitationEndpoint
{
    /// <summary><c>POST /api/v1/staff/{id}/invitation</c>: 204; 404 unknown; 409 already accepted.</summary>
    public static RouteHandlerBuilder MapResendStaffInvitation(this IEndpointRouteBuilder staff) =>
        staff.MapPost("/{id:guid}/invitation", async (Guid id, ResendStaffInvitationHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, ct)).Match(TypedResults.NoContent))
            .WithName("ResendStaffInvitation")
            .WithSummary("Send a staff invitation again")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(AuthPolicies.Admin);
}
