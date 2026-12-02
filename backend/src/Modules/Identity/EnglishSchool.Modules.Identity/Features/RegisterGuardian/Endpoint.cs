using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.RegisterGuardian;

internal static class RegisterGuardianEndpoint
{
    /// <summary><c>POST /api/v1/auth/register/guardian</c>. Same 202 behaviour as adult registration.</summary>
    public static RouteHandlerBuilder MapRegisterGuardian(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/register/guardian", async (
                RegisterGuardianCommand command, RegisterGuardianHandler handler, HttpContext http, CancellationToken ct) =>
                (await handler.HandleAsync(command, http.Connection.RemoteIpAddress, ct))
                    .Match(() => TypedResults.Accepted((string?)null)))
            .WithValidation<RegisterGuardianCommand>()
            .WithName("RegisterGuardian")
            .WithSummary("Register a parent or guardian")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
