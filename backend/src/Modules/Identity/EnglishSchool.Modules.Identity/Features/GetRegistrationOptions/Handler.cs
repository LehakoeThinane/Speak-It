using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Identity.Features.GetRegistrationOptions;

/// <summary>Lists countries that are not blocked, and the current privacy-policy version. Public data.</summary>
internal sealed class GetRegistrationOptionsHandler(IdentityModuleDbContext db, IOptions<IdentityModuleOptions> options)
{
    public async Task<RegistrationOptionsResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var countries = await db.CountryRules.AsNoTracking()
            .Where(c => !c.IsBlocked)
            .OrderBy(c => c.CountryCode)
            .Select(c => new CountryOption(c.CountryCode, c.AdultAge))
            .ToListAsync(cancellationToken);

        return new RegistrationOptionsResponse(options.Value.CurrentPrivacyPolicyVersion, countries);
    }
}
