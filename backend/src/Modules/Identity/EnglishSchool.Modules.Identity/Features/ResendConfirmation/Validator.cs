using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.ResendConfirmation;

internal sealed class ResendConfirmationValidator : AbstractValidator<ResendConfirmationCommand>
{
    public ResendConfirmationValidator() => RuleFor(c => c.Email).ValidEmail();
}
