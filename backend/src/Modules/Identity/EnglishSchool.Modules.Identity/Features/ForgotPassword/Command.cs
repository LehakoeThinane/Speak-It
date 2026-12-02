namespace EnglishSchool.Modules.Identity.Features.ForgotPassword;

/// <summary>Ask for a password-reset link.</summary>
/// <param name="Email">The sign-in email.</param>
public sealed record ForgotPasswordCommand(string Email);
