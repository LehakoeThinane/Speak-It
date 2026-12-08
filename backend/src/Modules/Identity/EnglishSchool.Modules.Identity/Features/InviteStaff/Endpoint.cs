using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.InviteStaff;

internal static class InviteStaffEndpoint
{
    /// <summary><c>POST /api/v1/staff</c>: 201 with the user ID; 409 if the email is in use; 400 for bad fields.</summary>
    public static RouteHandlerBuilder MapInviteStaff(this IEndpointRouteBuilder staff) =>
        staff.MapPost("/", async (InviteStaffCommand command, InviteStaffHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(r => TypedResults.Created($"/api/v1/staff/{r.Id}", r)))
            .WithValidation<InviteStaffCommand>()
            .WithName("InviteStaff")
            .WithSummary("Invite a tutor or admin")
            .Produces<InviteStaffResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(AuthPolicies.Admin);
}
