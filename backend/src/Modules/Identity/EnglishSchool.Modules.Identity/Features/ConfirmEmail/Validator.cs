using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.ConfirmEmail;

internal sealed class ConfirmEmailValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailValidator()
    {
        RuleFor(c => c.UserId).NotEmpty().WithErrorCode("identity.confirmation_invalid");
        RuleFor(c => c.Token).NotEmpty().WithErrorCode("identity.confirmation_invalid")
            .MaximumLength(2000).WithErrorCode("identity.confirmation_invalid");
    }
}
