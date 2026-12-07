using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Features.SignIn;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.SignInChild;

/// <summary>
/// Username and PIN sign-in for children (ADR 0007). Lockout after 5 wrong PINs; the session lasts 8 hours and is
/// never extended. Only child users can sign in here.
/// </summary>
internal sealed class SignInChildHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    TimeProvider timeProvider)
{
    internal static readonly Error InvalidCredentials =
        Error.Unauthorized("identity.invalid_credentials", "The username or PIN is wrong.");

    public async Task<Result> HandleAsync(SignInChildCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(command.Username.Trim());
        if (user is null || user.Kind != UserKind.Child)
        {
            return InvalidCredentials;
        }

        var check = await signInManager.CheckPasswordSignInAsync(user, command.Pin, lockoutOnFailure: true);
        if (check.IsLockedOut)
        {
            return SignInHandler.LockedOut;
        }

        if (!check.Succeeded)
        {
            return InvalidCredentials;
        }

        await signInManager.SignInAsync(user, SessionSetup.ChildSessionProperties(timeProvider.GetUtcNow()));
        return Result.Success();
    }
}
