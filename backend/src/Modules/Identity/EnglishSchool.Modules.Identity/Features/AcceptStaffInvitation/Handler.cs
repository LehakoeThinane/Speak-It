using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.AcceptStaffInvitation;

/// <summary>
/// Sets the invited staff member's password and confirms their email (they proved they own it by using the link).
/// Unknown users, non-staff, already-accepted invitations and bad or expired tokens all give the same error.
/// Two-factor set-up follows at first sign-in (Stage 2 step 2).
/// </summary>
internal sealed class AcceptStaffInvitationHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider)
{
    internal static readonly Error Invalid =
        Error.Validation("identity.invitation_invalid", "The invitation link is invalid or has expired.");

    public async Task<Result> HandleAsync(AcceptStaffInvitationCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(command.UserId.ToString());
        var token = UrlSafeToken.TryDecode(command.Token);
        if (user is not { Kind: UserKind.Staff, EmailConfirmed: false } || token is null)
        {
            return Invalid;
        }

        var result = await userManager.ResetPasswordAsync(user, token, command.Password);
        if (!result.Succeeded)
        {
            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? Invalid
                : Error.Validation(
                    "identity.password_invalid",
                    "The password does not meet the policy.",
                    IdentitySetup.ToFieldErrors(result.Errors, "password"));
        }

        user.EmailConfirmed = true;
        await userManager.UpdateAsync(user);

        db.Set<AuditEntry>().Add(AuditEntry.Create(
            user.Id, "staff.invitation_accepted", "user", user.Id, null, timeProvider.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
