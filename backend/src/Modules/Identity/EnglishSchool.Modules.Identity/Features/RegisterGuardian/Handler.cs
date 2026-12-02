using System.Net;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Identity.Features.RegisterGuardian;

/// <summary>Creates the user (role AccountHolder) and a Guardian account with the guardian's own consent.</summary>
internal sealed class RegisterGuardianHandler(HolderRegistration registration)
{
    private static readonly string[] GuardianRoles = [Roles.AccountHolder];

    public async Task<Result> HandleAsync(RegisterGuardianCommand command, IPAddress? clientIp, CancellationToken cancellationToken)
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
            GuardianRoles,
            userId => Account.CreateGuardian(userId, country.Value, command.PrivacyPolicyVersion, clientIp, now),
            cancellationToken);
    }
}
