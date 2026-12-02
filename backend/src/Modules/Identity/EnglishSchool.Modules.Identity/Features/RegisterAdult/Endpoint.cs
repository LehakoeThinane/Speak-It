using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.RegisterAdult;

internal static class RegisterAdultEndpoint
{
    /// <summary>
    /// <c>POST /api/v1/auth/register/adult</c>. Always 202 when the input is valid, including when the email is already
    /// registered (the owner is emailed instead), so the response never reveals which emails have accounts.
    /// </summary>
    public static RouteHandlerBuilder MapRegisterAdult(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/register/adult", async (
                RegisterAdultCommand command, RegisterAdultHandler handler, HttpContext http, CancellationToken ct) =>
                (await handler.HandleAsync(command, http.Connection.RemoteIpAddress, ct))
                    .Match(() => TypedResults.Accepted((string?)null)))
            .WithValidation<RegisterAdultCommand>()
            .WithName("RegisterAdult")
            .WithSummary("Register an adult learning for themselves")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
