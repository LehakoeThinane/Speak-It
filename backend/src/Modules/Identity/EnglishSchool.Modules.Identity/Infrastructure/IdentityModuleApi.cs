using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>Implements Identity's public contract for other modules.</summary>
internal sealed class IdentityModuleApi(UserManager<ApplicationUser> userManager) : IIdentityModule
{
    public async Task<EmailConfirmationToken?> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not { Kind: not UserKind.Child, Email: { } email, EmailConfirmed: false })
        {
            return null;
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        return new EmailConfirmationToken(user.Id, email, UrlSafeToken.Encode(token));
    }

    public async Task<EmailConfirmationToken?> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not { Kind: not UserKind.Child, Email: { } email })
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return new EmailConfirmationToken(user.Id, email, UrlSafeToken.Encode(token));
    }

    public async Task<EmailConfirmationToken?> CreateStaffInvitationTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not { Kind: UserKind.Staff, Email: { } email, EmailConfirmed: false })
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return new EmailConfirmationToken(user.Id, email, UrlSafeToken.Encode(token));
    }

    public async Task<string?> GetEmailAddressAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user?.Email;
    }
}
