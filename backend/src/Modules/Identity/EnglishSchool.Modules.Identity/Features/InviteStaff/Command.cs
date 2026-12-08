namespace EnglishSchool.Modules.Identity.Features.InviteStaff;

/// <summary>An admin invites a tutor or admin by email.</summary>
/// <param name="Email">Where the invitation goes. Must not already belong to any user.</param>
/// <param name="Roles">One or both of "Admin" and "Tutor".</param>
public sealed record InviteStaffCommand(string Email, IReadOnlyList<string> Roles);

/// <summary>The invited staff member's user ID.</summary>
public sealed record InviteStaffResponse(Guid Id);
