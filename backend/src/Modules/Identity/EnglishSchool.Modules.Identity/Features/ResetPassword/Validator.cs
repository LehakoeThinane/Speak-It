using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.ResetPassword;

internal sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(c => c.UserId).NotEmpty().WithErrorCode("identity.reset_invalid");
        RuleFor(c => c.Token).NotEmpty().WithErrorCode("identity.reset_invalid")
            .MaximumLength(2000).WithErrorCode("identity.reset_invalid");
        RuleFor(c => c.NewPassword).PasswordPresent();
    }
}
