using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>Implements Identity's public contract for other modules.</summary>
internal sealed class IdentityModuleApi(UserManager<ApplicationUser> userManager, IdentityModuleDbContext db) : IIdentityModule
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

    public async Task<AccountMembers?> GetAccountMembersAsync(Guid accountId, CancellationToken cancellationToken)
    {
        // The caller passes a trusted account ID (see the contract), and background jobs have no current account,
        // so the account filter is lifted here and the lookup is by that ID only.
        var account = await db.Accounts.IgnoreQueryFilters().AsNoTracking()
            .Where(a => a.Id == accountId)
            .Select(a => new { a.Id, a.HolderUserId })
            .SingleOrDefaultAsync(cancellationToken);
        if (account is null)
        {
            return null;
        }

        var learners = await db.Learners.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.AccountId == accountId)
            .OrderBy(l => l.CreatedAt)
            .Select(l => new AccountLearner(l.Id, l.UserId))
            .ToListAsync(cancellationToken);
        return new AccountMembers(account.Id, account.HolderUserId, learners);
    }
}
