using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Identity.Features.ResetChildPin;

/// <summary>
/// Sets a child's PIN. The learner is found through the account filter (another account's child is a 404), must be a
/// PIN learner, and the caller must hold a guardian account. Clears any lockout, and changes the security stamp so the
/// child's existing sessions end.
/// </summary>
internal sealed class ResetChildPinHandler(IdentityModuleDbContext db, UserManager<ApplicationUser> userManager)
{
    public async Task<Result> HandleAsync(Guid learnerId, ResetChildPinCommand command, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (account is not { Type: AccountType.Guardian })
        {
            return IdentityErrors.NotAGuardian;
        }

        var learner = await db.Learners.AsNoTracking().SingleOrDefaultAsync(l => l.Id == learnerId, cancellationToken);
        if (learner is null)
        {
            return IdentityErrors.LearnerNotFound;
        }

        var child = await userManager.FindByIdAsync(learner.UserId.ToString());
        if (child is not { Kind: UserKind.Child })
        {
            return IdentityErrors.NotAChildLearner;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(child);
        var result = await userManager.ResetPasswordAsync(child, token, command.Pin);
        if (!result.Succeeded)
        {
            return Error.Validation("identity.pin_invalid", "The PIN does not meet the rules.", IdentitySetup.ToFieldErrors(result.Errors, "pin"));
        }

        await userManager.SetLockoutEndDateAsync(child, null);
        await userManager.ResetAccessFailedCountAsync(child);
        return Result.Success();
    }
}
