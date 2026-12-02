namespace EnglishSchool.Modules.Identity.Features.RegisterAdult;

/// <summary>Sign up as an adult learning for yourself.</summary>
/// <param name="Email">Sign-in email; a confirmation link is sent here.</param>
/// <param name="Password">At least 12 characters.</param>
/// <param name="DisplayName">How the learner is shown, up to 50 characters.</param>
/// <param name="BirthYear">Only the year is stored. Must make the person an adult in <paramref name="CountryCode"/>.</param>
/// <param name="CountryCode">ISO 3166-1 alpha-2.</param>
/// <param name="PrivacyPolicyVersion">The version of the privacy policy the person accepted.</param>
public sealed record RegisterAdultCommand(
    string Email,
    string Password,
    string DisplayName,
    int BirthYear,
    string CountryCode,
    string PrivacyPolicyVersion);
