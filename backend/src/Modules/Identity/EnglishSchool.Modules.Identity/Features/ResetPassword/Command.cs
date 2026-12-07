namespace EnglishSchool.Modules.Identity.Features.ResetPassword;

/// <summary>Set a new password using the link from the reset email.</summary>
/// <param name="UserId">The <c>userId</c> query value from the link.</param>
/// <param name="Token">The <c>token</c> query value from the link (base64url).</param>
/// <param name="NewPassword">At least 12 characters.</param>
public sealed record ResetPasswordCommand(Guid UserId, string Token, string NewPassword);
