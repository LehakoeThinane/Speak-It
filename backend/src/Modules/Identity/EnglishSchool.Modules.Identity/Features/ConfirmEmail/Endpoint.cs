using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ConfirmEmail;

internal static class ConfirmEmailEndpoint
{
    /// <summary><c>POST /api/v1/auth/confirm-email</c>: 204 when confirmed, 400 for any invalid link.</summary>
    public static RouteHandlerBuilder MapConfirmEmail(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/confirm-email", async (ConfirmEmailCommand command, ConfirmEmailHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(TypedResults.NoContent))
            .WithValidation<ConfirmEmailCommand>()
            .WithName("ConfirmEmail")
            .WithSummary("Confirm an email address from the link in the confirmation email")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
