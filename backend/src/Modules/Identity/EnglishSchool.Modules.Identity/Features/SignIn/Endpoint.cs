using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.SignIn;

internal static class SignInEndpoint
{
    /// <summary>
    /// <c>POST /api/v1/auth/sign-in</c>: 204 and a session cookie; 401 wrong details; 403 email not confirmed;
    /// 423 locked out. Fetch a new antiforgery token afterwards (tokens are bound to the user).
    /// </summary>
    public static RouteHandlerBuilder MapSignIn(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/sign-in", async (SignInCommand command, SignInHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(TypedResults.NoContent))
            .WithValidation<SignInCommand>()
            .WithName("SignIn")
            .WithSummary("Sign in with email and password")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
