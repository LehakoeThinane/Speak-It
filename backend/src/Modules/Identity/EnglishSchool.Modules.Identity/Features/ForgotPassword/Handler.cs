using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Features.ForgotPassword;

/// <summary>
/// Queues a reset email for an email user. Always succeeds, so it can't be used to find registered emails.
/// Children have no self-service reset (their guardian resets the PIN).
/// </summary>
internal sealed class ForgotPasswordHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider)
{
    public async Task<Result> HandleAsync(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(command.Email.Trim());
        if (user is { Kind: not UserKind.Child })
        {
            var now = timeProvider.GetUtcNow();
            db.Set<OutboxMessage>().Add(OutboxMessage.From(new PasswordResetRequested(Guid.CreateVersion7(), now, user.Id), now));
            await db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
