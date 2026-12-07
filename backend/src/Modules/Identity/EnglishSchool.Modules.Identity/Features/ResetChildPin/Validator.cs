using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.ResetChildPin;

internal sealed class ResetChildPinValidator : AbstractValidator<ResetChildPinCommand>
{
    public ResetChildPinValidator() => RuleFor(c => c.Pin).ValidPinFormat();
}
