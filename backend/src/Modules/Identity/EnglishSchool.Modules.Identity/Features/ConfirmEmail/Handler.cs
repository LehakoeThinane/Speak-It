using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.ConfirmEmail;

/// <summary>
/// Confirms an account holder's email. Unknown users, children, bad and expired tokens all give the same error,
/// so the endpoint can't be used to probe user IDs. Confirming twice is fine.
/// </summary>
internal sealed class ConfirmEmailHandler(UserManager<ApplicationUser> userManager)
{
    internal static readonly Error Invalid = Error.Validation(
        "identity.confirmation_invalid", "The confirmation link is invalid or has expired.");

    public async Task<Result> HandleAsync(ConfirmEmailCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(command.UserId.ToString());
        if (user is null || user.Kind == UserKind.Child)
        {
            return Invalid;
        }

        if (user.EmailConfirmed)
        {
            return Result.Success();
        }

        var token = UrlSafeToken.TryDecode(command.Token);
        if (token is null)
        {
            return Invalid;
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        return result.Succeeded ? Result.Success() : Invalid;
    }
}
