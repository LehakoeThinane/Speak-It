using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.RegisterAdult;

internal sealed class RegisterAdultValidator : AbstractValidator<RegisterAdultCommand>
{
    public RegisterAdultValidator()
    {
        RuleFor(c => c.Email).ValidEmail();
        RuleFor(c => c.Password).PasswordPresent();
        RuleFor(c => c.DisplayName).ValidDisplayName();
        RuleFor(c => c.BirthYear).PlausibleBirthYear();
        RuleFor(c => c.CountryCode).ValidCountryCode();
        RuleFor(c => c.PrivacyPolicyVersion).PolicyVersionPresent();
    }
}
