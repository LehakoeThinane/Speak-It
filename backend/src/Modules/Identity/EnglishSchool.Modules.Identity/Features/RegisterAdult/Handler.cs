using System.Net;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Identity.Features.RegisterAdult;

/// <summary>
/// Creates the user (roles AccountHolder + Learner), an Adult account holding them as its only learner, and their
/// privacy-policy consent. Under-age and blocked-country sign-ups are rejected before anything is created.
/// </summary>
internal sealed class RegisterAdultHandler(HolderRegistration registration)
{
    private static readonly string[] AdultRoles = [Roles.AccountHolder, Roles.Learner];

    public async Task<Result> HandleAsync(RegisterAdultCommand command, IPAddress? clientIp, CancellationToken cancellationToken)
    {
        var policy = registration.CheckPolicyVersion(command.PrivacyPolicyVersion);
        if (policy.IsFailure)
        {
            return policy;
        }

        var country = await registration.FindCountryAsync(command.CountryCode, cancellationToken);
        if (country.IsFailure)
        {
            return country.Error;
        }

        var now = registration.Now;
        return await registration.RegisterAsync(
            command.Email,
            command.Password,
            AdultRoles,
            userId => Account.CreateAdult(
                userId, country.Value, command.DisplayName, command.BirthYear, command.PrivacyPolicyVersion, clientIp, now),
            cancellationToken);
    }
}
