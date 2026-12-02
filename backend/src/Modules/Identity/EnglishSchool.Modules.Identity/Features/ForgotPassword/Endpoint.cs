using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ForgotPassword;

internal static class ForgotPasswordEndpoint
{
    /// <summary><c>POST /api/v1/auth/forgot-password</c>: always 202 for a well-formed email.</summary>
    public static RouteHandlerBuilder MapForgotPassword(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/forgot-password", async (ForgotPasswordCommand command, ForgotPasswordHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(() => TypedResults.Accepted((string?)null)))
            .WithValidation<ForgotPasswordCommand>()
            .WithName("ForgotPassword")
            .WithSummary("Email a password-reset link")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
