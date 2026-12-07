using System.Security.Claims;
using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Adds the account and learner IDs to the session, so <see cref="ClaimsCurrentAccount"/> can scope queries without a
/// database lookup per request. Re-run whenever Identity revalidates the security stamp.
/// </summary>
internal sealed class AccountClaimsFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IOptions<IdentityOptions> options,
    IdentityModuleDbContext db)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(IdentityClaimTypes.UserKind, user.Kind.ToString()));

        // The signed-in user has no account yet, so read across accounts deliberately.
        var learner = await db.Learners.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.UserId == user.Id)
            .Select(l => new { l.Id, l.AccountId })
            .SingleOrDefaultAsync();

        var accountId = user.Kind == UserKind.Holder
            ? await db.Accounts.IgnoreQueryFilters().AsNoTracking()
                .Where(a => a.HolderUserId == user.Id).Select(a => (Guid?)a.Id).SingleOrDefaultAsync()
            : learner?.AccountId;

        if (accountId is { } account)
        {
            identity.AddClaim(new Claim(IdentityClaimTypes.AccountId, account.ToString()));
        }

        if (learner is not null)
        {
            identity.AddClaim(new Claim(IdentityClaimTypes.LearnerId, learner.Id.ToString()));
        }

        return identity;
    }
}
