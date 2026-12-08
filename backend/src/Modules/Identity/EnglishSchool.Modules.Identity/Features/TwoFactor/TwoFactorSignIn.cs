using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Results;
using EnglishSchool.SharedKernel.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.TwoFactor;

/// <summary>The second sign-in step. Send exactly one of <paramref name="Code"/> and <paramref name="RecoveryCode"/>.</summary>
/// <param name="Code">The 6-digit code from the authenticator app.</param>
/// <param name="RecoveryCode">One of the single-use recovery codes, if the phone is lost.</param>
/// <param name="RememberMe">Keep the session for 14 days on this device.</param>
public sealed record TwoFactorSignInCommand(string? Code, string? RecoveryCode, bool RememberMe);

internal sealed class TwoFactorSignInValidator : AbstractValidator<TwoFactorSignInCommand>
{
    public TwoFactorSignInValidator()
    {
        RuleFor(c => c)
            .Must(c => string.IsNullOrWhiteSpace(c.Code) != string.IsNullOrWhiteSpace(c.RecoveryCode))
            .WithName("code")
            .WithErrorCode("identity.two_factor_code_required");
        RuleFor(c => c.Code).MaximumLength(10);
        RuleFor(c => c.RecoveryCode).MaximumLength(20);
    }
}

/// <summary>
/// Finishes a sign-in that needs a second factor, using Identity's own methods: they read the pending cookie set by
/// the password step, count wrong codes towards lockout, and mark the session as signed in with two-factor.
/// No pending cookie, a wrong code and an expired step all give the same error.
/// </summary>
internal sealed class TwoFactorSignInHandler(SignInManager<ApplicationUser> signInManager)
{
    internal static readonly Error InvalidCode =
        Error.Unauthorized("identity.two_factor_invalid", "That code is wrong or has expired.");

    public async Task<Result> HandleAsync(TwoFactorSignInCommand command, CancellationToken cancellationToken)
    {
        var result = string.IsNullOrWhiteSpace(command.Code)
            ? await signInManager.TwoFactorRecoveryCodeSignInAsync(RecoveryCode(command.RecoveryCode))
            : await signInManager.TwoFactorAuthenticatorSignInAsync(Digits(command.Code), command.RememberMe, rememberClient: false);

        if (result.IsLockedOut)
        {
            return Features.SignIn.SignInHandler.LockedOut;
        }

        return result.Succeeded ? Result.Success() : InvalidCode;
    }

    /// <summary>Authenticator codes are digits; people type them with spaces ("123 456").</summary>
    private static string Digits(string? code) => new((code ?? string.Empty).Where(char.IsDigit).ToArray());

    /// <summary>Recovery codes look like "ABCDE-12345" and are matched exactly, so only spaces are removed.</summary>
    private static string RecoveryCode(string? code) =>
        (code ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
}

internal static class TwoFactorSignInEndpoint
{
    /// <summary><c>POST /api/v1/auth/sign-in/two-factor</c>: 204 and a session; 401 wrong code; 423 locked out.</summary>
    public static RouteHandlerBuilder MapTwoFactorSignIn(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/sign-in/two-factor", async (TwoFactorSignInCommand command, TwoFactorSignInHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(command, ct)).Match(TypedResults.NoContent))
            .WithValidation<TwoFactorSignInCommand>()
            .WithName("SignInTwoFactor")
            .WithSummary("Finish signing in with an authenticator or recovery code")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);
}
