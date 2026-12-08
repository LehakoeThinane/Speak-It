using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.AcceptStaffInvitation;

internal sealed class AcceptStaffInvitationValidator : AbstractValidator<AcceptStaffInvitationCommand>
{
    public AcceptStaffInvitationValidator()
    {
        RuleFor(c => c.Token).NotEmpty().MaximumLength(2000);
        RuleFor(c => c.Password).NotEmpty().MaximumLength(256).WithErrorCode("identity.password_invalid");
    }
}
