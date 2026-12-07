using System.Net;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Identity.Features.AddChild;

/// <summary>
/// Adds a child to the caller's guardian account: a child user (username + PIN, role Learner), the learner, and the
/// guardian's consent for that child, all in one transaction. The account is read through the account filter, so
/// a caller can only ever add to their own account.
/// </summary>
internal sealed class AddChildHandler(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    IOptions<IdentityModuleOptions> options,
    TimeProvider timeProvider)
{
    public async Task<Result<AddChildResponse>> HandleAsync(
        AddChildCommand command, IPAddress? clientIp, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.Include(a => a.Learners).Include(a => a.Consents)
            .SingleOrDefaultAsync(cancellationToken);
        if (account is null)
        {
            return IdentityErrors.NotAGuardian;
        }

        var username = command.Username.Trim().ToLowerInvariant();
        if (await userManager.FindByNameAsync(username) is not null)
        {
            return IdentityErrors.UsernameTaken;
        }

        var country = await db.CountryRules.AsNoTracking().SingleAsync(c => c.CountryCode == account.CountryCode, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var child = new ApplicationUser { Id = Guid.CreateVersion7(), Kind = UserKind.Child, UserName = username, CreatedAt = now };

        // Domain rules first (guardian only, child not an adult): nothing is created if they fail.
        var learner = account.AddChild(
            child.Id, command.DisplayName, command.BirthYear, country, options.Value.CurrentPrivacyPolicyVersion, clientIp, now);
        if (learner.IsFailure)
        {
            return learner.Error;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var created = await userManager.CreateAsync(child, command.Pin);
        if (!created.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return IdentitySetup.IsDuplicate(created)
                ? IdentityErrors.UsernameTaken
                : Error.Validation("identity.pin_invalid", "The PIN does not meet the rules.", IdentitySetup.ToFieldErrors(created.Errors, "pin"));
        }

        var role = await userManager.AddToRoleAsync(child, Roles.Learner);
        if (!role.Succeeded)
        {
            throw new InvalidOperationException($"Could not add the Learner role: {string.Join(", ", role.Errors.Select(e => e.Code))}");
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddChildResponse(learner.Value.Id);
    }
}
