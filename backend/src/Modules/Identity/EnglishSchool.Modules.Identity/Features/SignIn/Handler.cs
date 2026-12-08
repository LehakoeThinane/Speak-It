using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.SignIn;

/// <summary>
/// Email and password sign-in. Wrong email and wrong password give the same error. Lockout counts every failure.
/// "Email not confirmed" is only revealed after the correct password, so it can't be used to probe accounts.
/// Children cannot use this path; they sign in with username and PIN.
/// Users with two-factor switched on are not signed in yet: they get a short-lived "two-factor pending" cookie
/// (Identity's own scheme) and finish at <c>/auth/sign-in/two-factor</c>.
/// </summary>
internal sealed class SignInHandler(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
{
    internal static readonly Error InvalidCredentials =
        Error.Unauthorized("identity.invalid_credentials", "The email or password is wrong.");

    internal static readonly Error LockedOut =
        Error.Locked("identity.locked_out", "Too many failed attempts. Try again in 15 minutes.");

    internal static readonly Error EmailNotConfirmed =
        Error.Forbidden("identity.email_not_confirmed", "Please confirm your email address first.");

    public async Task<Result<SignInResponse>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(command.Email.Trim());
        if (user is null || user.Kind == UserKind.Child)
        {
            return InvalidCredentials;
        }

        var check = await signInManager.CheckPasswordSignInAsync(user, command.Password, lockoutOnFailure: true);
        if (check.IsLockedOut)
        {
            return LockedOut;
        }

        if (!check.Succeeded)
        {
            return InvalidCredentials;
        }

        if (!user.EmailConfirmed)
        {
            return EmailNotConfirmed;
        }

        if (user.TwoFactorEnabled)
        {
            await signInManager.Context.SignInAsync(
                IdentityConstants.TwoFactorUserIdScheme, TwoFactorPending(user.Id), new AuthenticationProperties());
            return new SignInResponse(TwoFactorRequired: true);
        }

        await signInManager.SignInAsync(user, isPersistent: command.RememberMe);
        return new SignInResponse(TwoFactorRequired: false);
    }

    /// <summary>The same principal Identity's own PasswordSignInAsync stores for the two-factor step.</summary>
    private static ClaimsPrincipal TwoFactorPending(Guid userId)
    {
        var identity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
        identity.AddClaim(new Claim(ClaimTypes.Name, userId.ToString()));
        return new ClaimsPrincipal(identity);
    }
}
