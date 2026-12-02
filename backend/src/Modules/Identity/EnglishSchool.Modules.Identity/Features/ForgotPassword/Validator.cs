using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.ForgotPassword;

internal sealed class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator() => RuleFor(c => c.Email).ValidEmail();
}
