using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.InviteStaff;

/// <summary>
/// Creates the staff user with no password (they can't sign in until they accept), gives them the roles, records
/// the action in the audit log and queues the invitation email, all in one transaction.
/// </summary>
internal sealed class InviteStaffHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    ICurrentAccount caller,
    TimeProvider timeProvider)
{
    internal static readonly Error EmailInUse =
        Error.Conflict("identity.email_in_use", "This email already belongs to a user.");

    public async Task<Result<InviteStaffResponse>> HandleAsync(InviteStaffCommand command, CancellationToken cancellationToken)
    {
        var email = command.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return EmailInUse;
        }

        var now = timeProvider.GetUtcNow();
        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            Kind = UserKind.Staff,
            UserName = email,
            Email = email,
            CreatedAt = now,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var created = await userManager.CreateAsync(user);
        if (!created.Succeeded)
        {
            return IdentitySetup.IsDuplicate(created)
                ? EmailInUse
                : throw new InvalidOperationException($"Creating a staff user failed: {created}");
        }

        var roles = await userManager.AddToRolesAsync(user, command.Roles);
        if (!roles.Succeeded)
        {
            throw new InvalidOperationException($"Adding staff roles failed: {roles}");
        }

        db.Set<AuditEntry>().Add(AuditEntry.Create(
            caller.UserId, "staff.invited", "user", user.Id, new { roles = command.Roles }, now));
        db.Set<OutboxMessage>().Add(OutboxMessage.From(new StaffInvited(Guid.CreateVersion7(), now, user.Id), now));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new InviteStaffResponse(user.Id);
    }
}
