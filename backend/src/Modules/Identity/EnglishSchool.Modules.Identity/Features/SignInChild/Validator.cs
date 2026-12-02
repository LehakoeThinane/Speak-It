using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.SignInChild;

internal sealed class SignInChildValidator : AbstractValidator<SignInChildCommand>
{
    public SignInChildValidator()
    {
        // Presence and sanity bounds only. Wrong formats fall through to the same 401 as wrong values,
        // so the endpoint answers every failed attempt the same way.
        RuleFor(c => c.Username).NotEmpty().WithErrorCode("identity.username_required")
            .MaximumLength(256).WithErrorCode("identity.invalid_credentials");
        RuleFor(c => c.Pin).NotEmpty().WithErrorCode("identity.pin_required")
            .MaximumLength(128).WithErrorCode("identity.invalid_credentials");
    }
}
