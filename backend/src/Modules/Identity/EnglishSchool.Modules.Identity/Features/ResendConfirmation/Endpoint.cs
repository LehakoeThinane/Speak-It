using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ResendConfirmation;

internal static class ResendConfirmationEndpoint
{
    /// <summary><c>POST /api/v1/auth/resend-confirmation</c>: always 202 for a well-formed email.</summary>
    public static RouteHandlerBuilder MapResendConfirmation(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/resend-confirmation", async (
                ResendConfirmationCommand command, ResendConfirmationHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(() => TypedResults.Accepted((string?)null)))
            .WithValidation<ResendConfirmationCommand>()
            .WithName("ResendConfirmation")
            .WithSummary("Send the email confirmation link again")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
