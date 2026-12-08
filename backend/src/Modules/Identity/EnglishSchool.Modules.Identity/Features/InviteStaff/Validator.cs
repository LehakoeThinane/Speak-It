using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.InviteStaff;

internal sealed class InviteStaffValidator : AbstractValidator<InviteStaffCommand>
{
    internal static readonly string[] StaffRoles = [Roles.Admin, Roles.Tutor];

    public InviteStaffValidator()
    {
        RuleFor(c => c.Email).ValidEmail();
        RuleFor(c => c.Roles)
            .NotEmpty().WithErrorCode("identity.staff_roles_required")
            .Must(roles => roles.All(StaffRoles.Contains) && roles.Distinct().Count() == roles.Count)
            .WithErrorCode("identity.staff_roles_invalid");
    }
}
