using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Identity.Features.ListStaff;

/// <summary>A staff member as admins see them.</summary>
/// <param name="Id">User ID.</param>
/// <param name="Email">Their email (also their sign-in name).</param>
/// <param name="Roles">"Admin" and/or "Tutor".</param>
/// <param name="Status">"Invited" until they accept, then "Active".</param>
/// <param name="TwoFactorEnabled">Whether they have set up an authenticator app.</param>
public sealed record StaffMemberResponse(Guid Id, string Email, IReadOnlyList<string> Roles, string Status, bool TwoFactorEnabled);

internal sealed class ListStaffHandler(IdentityModuleDbContext db)
{
    public async Task<IReadOnlyList<StaffMemberResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var rows = await (
                from user in db.Users
                where user.Kind == UserKind.Staff
                orderby user.Email
                select new
                {
                    user.Id,
                    user.Email,
                    user.EmailConfirmed,
                    user.TwoFactorEnabled,
                    Roles = (from ur in db.UserRoles
                             join role in db.Roles on ur.RoleId equals role.Id
                             where ur.UserId == user.Id
                             orderby role.Name
                             select role.Name).ToList(),
                })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new StaffMemberResponse(
                r.Id, r.Email ?? string.Empty, r.Roles.OfType<string>().ToList(), r.EmailConfirmed ? "Active" : "Invited", r.TwoFactorEnabled))
            .ToList();
    }
}
