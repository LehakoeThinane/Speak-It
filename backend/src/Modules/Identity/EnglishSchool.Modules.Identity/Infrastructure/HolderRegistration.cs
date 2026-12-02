using System.Net;
using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// The steps adult and guardian sign-up share: check the policy version and country, treat an existing email
/// without revealing it, and create the user, roles and account in one transaction (so the outbox events commit too).
/// </summary>
internal sealed class HolderRegistration(
    IdentityModuleDbContext db,
    UserManager<ApplicationUser> userManager,
    IOptions<IdentityModuleOptions> options,
    TimeProvider timeProvider)
{
    public DateTimeOffset Now => timeProvider.GetUtcNow();

    public Result CheckPolicyVersion(string acceptedVersion) =>
        acceptedVersion == options.Value.CurrentPrivacyPolicyVersion
            ? Result.Success()
            : Error.Validation(
                "identity.policy_outdated",
                "The accepted privacy policy version is not the current one.",
                new Dictionary<string, string[]> { ["privacyPolicyVersion"] = ["identity.policy_outdated"] });

    public async Task<Result<CountryRule>> FindCountryAsync(string countryCode, CancellationToken cancellationToken)
    {
        var code = countryCode.Trim().ToUpperInvariant();
        var country = await db.CountryRules.AsNoTracking().SingleOrDefaultAsync(c => c.CountryCode == code, cancellationToken);
        return country is null ? IdentityErrors.CountryUnknown : country;
    }

    /// <summary>
    /// Creates the user and the account built by <paramref name="createAccount"/>. If the email is already registered,
    /// nothing is created, the owner is emailed, and the caller still sees success (no account enumeration).
    /// </summary>
    public async Task<Result> RegisterAsync(
        string email,
        string password,
        IReadOnlyList<string> roles,
        Func<Guid, Result<Account>> createAccount,
        CancellationToken cancellationToken)
    {
        email = email.Trim();

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            await NotifyExistingAccountAsync(existing.Id, cancellationToken);
            return Result.Success();
        }

        var user = IdentitySetup.NewHolder(email, Now);

        // Check the domain rules before creating anything.
        var account = createAccount(user.Id);
        if (account.IsFailure)
        {
            return account.Error;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            if (IdentitySetup.IsDuplicate(created))
            {
                // Lost a race with another registration for the same email: same outcome as above.
                var winner = await userManager.FindByEmailAsync(email);
                if (winner is not null)
                {
                    await NotifyExistingAccountAsync(winner.Id, cancellationToken);
                }

                return Result.Success();
            }

            return Error.Validation(
                "identity.password_invalid",
                "The password does not meet the policy.",
                IdentitySetup.ToFieldErrors(created.Errors, "password"));
        }

        var roleResult = await userManager.AddToRolesAsync(user, roles);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not add roles: {string.Join(", ", roleResult.Errors.Select(e => e.Code))}");
        }

        db.Accounts.Add(account.Value);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    private async Task NotifyExistingAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        db.Set<OutboxMessage>().Add(OutboxMessage.From(
            new ExistingAccountSignUpAttempted(Guid.CreateVersion7(), Now, userId), Now));
        await db.SaveChangesAsync(cancellationToken);
    }

    public static IPAddress? ClientIp(Microsoft.AspNetCore.Http.HttpContext http) => http.Connection.RemoteIpAddress;
}
