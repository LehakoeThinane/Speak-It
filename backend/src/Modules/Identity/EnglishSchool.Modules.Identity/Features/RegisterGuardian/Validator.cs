using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.RegisterGuardian;

internal sealed class RegisterGuardianValidator : AbstractValidator<RegisterGuardianCommand>
{
    public RegisterGuardianValidator()
    {
        RuleFor(c => c.Email).ValidEmail();
        RuleFor(c => c.Password).PasswordPresent();
        RuleFor(c => c.CountryCode).ValidCountryCode();
        RuleFor(c => c.PrivacyPolicyVersion).PolicyVersionPresent();
    }
}
