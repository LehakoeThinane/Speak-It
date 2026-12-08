using EnglishSchool.SharedKernel.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ListStaff;

internal static class ListStaffEndpoint
{
    /// <summary><c>GET /api/v1/staff</c>: every tutor and admin, invited or active.</summary>
    public static RouteHandlerBuilder MapListStaff(this IEndpointRouteBuilder staff) =>
        staff.MapGet("/", async (ListStaffHandler handler, CancellationToken ct) => TypedResults.Ok(await handler.HandleAsync(ct)))
            .WithName("ListStaff")
            .WithSummary("Tutors and admins")
            .Produces<IReadOnlyList<StaffMemberResponse>>()
            .RequireAuthorization(AuthPolicies.Admin);
}
