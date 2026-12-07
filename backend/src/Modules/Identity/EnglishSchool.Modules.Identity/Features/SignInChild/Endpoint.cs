using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.SignInChild;

internal static class SignInChildEndpoint
{
    /// <summary><c>POST /api/v1/auth/sign-in/child</c>: 204 and an 8-hour session cookie; 401 wrong details; 423 locked out.</summary>
    public static RouteHandlerBuilder MapSignInChild(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/sign-in/child", async (SignInChildCommand command, SignInChildHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(TypedResults.NoContent))
            .WithValidation<SignInChildCommand>()
            .WithName("SignInChild")
            .WithSummary("A child signs in with username and PIN")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
