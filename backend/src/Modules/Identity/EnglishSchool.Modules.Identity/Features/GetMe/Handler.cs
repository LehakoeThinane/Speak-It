using System.Security.Claims;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Identity.Features.GetMe;

/// <summary>
/// Builds the session view. Account data is read through the account-scoped query filters, so it can only ever
/// contain the caller's own account. A child sees only themselves, never their siblings.
/// </summary>
internal sealed class GetMeHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider)
{
    public async Task<Result<MeResponse>> HandleAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return Error.Unauthorized("unauthorized", "You need to sign in.");
        }

        var roles = (await userManager.GetRolesAsync(user)).Order(StringComparer.Ordinal).ToList();
        var meUser = new MeUser(
            user.Id,
            user.Kind.ToString(),
            user.Email,
            user.UserName ?? string.Empty,
            user.TwoFactorEnabled,
            principal.HasClaim(TwoFactorClaim.Type, TwoFactorClaim.Value));

        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (account is null)
        {
            return new MeResponse(meUser, null, [], roles);
        }

        var country = await db.CountryRules.AsNoTracking().SingleAsync(c => c.CountryCode == account.CountryCode, cancellationToken);
        var now = timeProvider.GetUtcNow();

        var learnersQuery = db.Learners.AsNoTracking();
        if (user.Kind == UserKind.Child)
        {
            learnersQuery = learnersQuery.Where(l => l.UserId == user.Id);
        }

        var learners = await learnersQuery
            .OrderBy(l => l.CreatedAt)
            .Join(db.Users, l => l.UserId, u => u.Id, (l, u) => new { Learner = l, u.UserName, u.Kind })
            .ToListAsync(cancellationToken);

        var meLearners = learners.Select(x => new MeLearner(
                x.Learner.Id,
                x.Learner.DisplayName,
                x.Learner.BirthYear,
                x.Learner.IsMinorIn(country, now),
                x.Learner.SignInType.ToString(),
                x.Kind == UserKind.Child ? x.UserName : null))
            .ToList();

        return new MeResponse(
            meUser,
            new MeAccount(account.Id, account.Type.ToString(), account.CountryCode, account.PreferredLanguage),
            meLearners,
            roles);
    }
}
