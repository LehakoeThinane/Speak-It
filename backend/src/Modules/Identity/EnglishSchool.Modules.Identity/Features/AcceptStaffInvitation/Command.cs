namespace EnglishSchool.Modules.Identity.Features.AcceptStaffInvitation;

/// <summary>An invited staff member sets their password from the emailed link.</summary>
/// <param name="UserId">From the link.</param>
/// <param name="Token">From the link.</param>
/// <param name="Password">At least 12 characters.</param>
public sealed record AcceptStaffInvitationCommand(Guid UserId, string Token, string Password);
