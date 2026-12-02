using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.SignIn;

internal sealed class SignInValidator : AbstractValidator<SignInCommand>
{
    public SignInValidator()
    {
        RuleFor(c => c.Email).ValidEmail();
        RuleFor(c => c.Password).PasswordPresent();
    }
}
