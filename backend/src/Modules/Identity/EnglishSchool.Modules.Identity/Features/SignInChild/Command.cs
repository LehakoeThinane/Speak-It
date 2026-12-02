namespace EnglishSchool.Modules.Identity.Features.SignInChild;

/// <summary>A child signs in with the username and PIN their guardian set.</summary>
/// <param name="Username">The child's username.</param>
/// <param name="Pin">The 6-digit PIN.</param>
public sealed record SignInChildCommand(string Username, string Pin);
