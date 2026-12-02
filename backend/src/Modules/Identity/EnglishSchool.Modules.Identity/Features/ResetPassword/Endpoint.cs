using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.ResetPassword;

internal static class ResetPasswordEndpoint
{
    /// <summary><c>POST /api/v1/auth/reset-password</c>: 204 on success; 400 for an invalid link or a weak password.</summary>
    public static RouteHandlerBuilder MapResetPassword(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/reset-password", async (ResetPasswordCommand command, ResetPasswordHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(TypedResults.NoContent))
            .WithValidation<ResetPasswordCommand>()
            .WithName("ResetPassword")
            .WithSummary("Set a new password from a reset link")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
