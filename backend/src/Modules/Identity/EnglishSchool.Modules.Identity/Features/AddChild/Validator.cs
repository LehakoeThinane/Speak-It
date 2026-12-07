using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.AddChild;

internal sealed class AddChildValidator : AbstractValidator<AddChildCommand>
{
    public AddChildValidator()
    {
        RuleFor(c => c.DisplayName).ValidDisplayName();
        RuleFor(c => c.BirthYear).PlausibleBirthYear();
        RuleFor(c => c.Username).ValidChildUsername();
        RuleFor(c => c.Pin).ValidPinFormat();
    }
}
