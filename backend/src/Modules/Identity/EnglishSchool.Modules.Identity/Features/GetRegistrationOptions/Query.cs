namespace EnglishSchool.Modules.Identity.Features.GetRegistrationOptions;

/// <summary>What the sign-up form needs: the policy version to accept and the countries people can sign up from.</summary>
/// <param name="PrivacyPolicyVersion">The version the user must accept; send it back when registering.</param>
/// <param name="Countries">Countries open for sign-up, by ISO code. The front end shows localised names.</param>
public sealed record RegistrationOptionsResponse(string PrivacyPolicyVersion, IReadOnlyList<CountryOption> Countries);

/// <summary>A country open for sign-up.</summary>
/// <param name="Code">ISO 3166-1 alpha-2.</param>
/// <param name="AdultAge">Age of adulthood there; younger people need a guardian account.</param>
public sealed record CountryOption(string Code, int AdultAge);
