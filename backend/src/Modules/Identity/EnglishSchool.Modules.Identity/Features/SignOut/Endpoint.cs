using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.SignOut;

internal static class SignOutEndpoint
{
    /// <summary><c>POST /api/v1/auth/sign-out</c>: ends the session and clears the cookie. No logic beyond Identity's.</summary>
    public static RouteHandlerBuilder MapSignOut(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/sign-out", SignOutAsync)
            .WithName("SignOut")
            .WithSummary("Sign out")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();

    private static async Task<NoContent> SignOutAsync(SignInManager<ApplicationUser> signInManager)
    {
        await signInManager.SignOutAsync();
        return TypedResults.NoContent();
    }
}
