using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.ResendStaffInvitation;

/// <summary>Queues the invitation email again for a staff member who hasn't accepted yet.</summary>
internal sealed class ResendStaffInvitationHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    ICurrentAccount caller,
    TimeProvider timeProvider)
{
    internal static readonly Error NotFound = Error.NotFound("identity.staff_not_found", "No such staff member.");

    internal static readonly Error AlreadyAccepted =
        Error.Conflict("identity.invitation_already_accepted", "This staff member has already accepted.");

    public async Task<Result> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not { Kind: UserKind.Staff })
        {
            return NotFound;
        }

        if (user.EmailConfirmed)
        {
            return AlreadyAccepted;
        }

        var now = timeProvider.GetUtcNow();
        db.Set<AuditEntry>().Add(AuditEntry.Create(caller.UserId, "staff.invitation_resent", "user", user.Id, null, now));
        db.Set<OutboxMessage>().Add(OutboxMessage.From(new StaffInvited(Guid.CreateVersion7(), now, user.Id), now));
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
