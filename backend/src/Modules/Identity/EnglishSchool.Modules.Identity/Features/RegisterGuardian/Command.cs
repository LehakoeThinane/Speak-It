namespace EnglishSchool.Modules.Identity.Features.RegisterGuardian;

/// <summary>Sign up as a parent or guardian. Children are added after signing in.</summary>
/// <param name="Email">Sign-in email; a confirmation link is sent here.</param>
/// <param name="Password">At least 12 characters.</param>
/// <param name="CountryCode">ISO 3166-1 alpha-2.</param>
/// <param name="PrivacyPolicyVersion">The version of the privacy policy the guardian accepted.</param>
public sealed record RegisterGuardianCommand(string Email, string Password, string CountryCode, string PrivacyPolicyVersion);
