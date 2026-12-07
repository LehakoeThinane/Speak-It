using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.ResetPassword;

/// <summary>
/// Resets an email user's password. Bad tokens and unknown users give the same error. A successful reset also
/// clears any lockout, and changes the security stamp so other sessions end.
/// </summary>
internal sealed class ResetPasswordHandler(UserManager<ApplicationUser> userManager)
{
    internal static readonly Error Invalid =
        Error.Validation("identity.reset_invalid", "The reset link is invalid or has expired.");

    public async Task<Result> HandleAsync(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(command.UserId.ToString());
        var token = UrlSafeToken.TryDecode(command.Token);
        if (user is null || user.Kind == UserKind.Child || token is null)
        {
            return Invalid;
        }

        var result = await userManager.ResetPasswordAsync(user, token, command.NewPassword);
        if (!result.Succeeded)
        {
            var isTokenProblem = result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken));
            return isTokenProblem
                ? Invalid
                : Error.Validation(
                    "identity.password_invalid",
                    "The password does not meet the policy.",
                    IdentitySetup.ToFieldErrors(result.Errors, "newPassword"));
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        return Result.Success();
    }
}
