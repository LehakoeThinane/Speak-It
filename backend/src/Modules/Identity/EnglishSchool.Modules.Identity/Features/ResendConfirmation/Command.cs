namespace EnglishSchool.Modules.Identity.Features.ResendConfirmation;

/// <summary>Ask for the confirmation email again.</summary>
/// <param name="Email">The email used at sign-up.</param>
public sealed record ResendConfirmationCommand(string Email);
