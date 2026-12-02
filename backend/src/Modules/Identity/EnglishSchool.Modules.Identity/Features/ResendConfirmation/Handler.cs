using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.ResendConfirmation;

/// <summary>
/// Queues a new confirmation email if the address belongs to an unconfirmed account holder. Always succeeds, so the
/// endpoint can't be used to find out which emails are registered.
/// </summary>
internal sealed class ResendConfirmationHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider)
{
    public async Task<Result> HandleAsync(ResendConfirmationCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(command.Email.Trim());
        if (user is { Kind: not UserKind.Child, EmailConfirmed: false })
        {
            var now = timeProvider.GetUtcNow();
            db.Set<OutboxMessage>().Add(OutboxMessage.From(
                new EmailConfirmationRequested(Guid.CreateVersion7(), now, user.Id), now));
            await db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
