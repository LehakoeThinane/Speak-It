namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>
/// Per-country rules owned by Identity: the age of adulthood and whether sign-up is blocked. No country is special in
/// code; admins change this data. (Pricing per country belongs to Billing.)
/// </summary>
public sealed class CountryRule
{
    public const int DefaultAdultAge = 18;

    private CountryRule()
    {
    }

    public CountryRule(string countryCode, int adultAge = DefaultAdultAge, bool isBlocked = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        CountryCode = countryCode.ToUpperInvariant();
        AdultAge = adultAge;
        IsBlocked = isBlocked;
    }

    /// <summary>ISO 3166-1 alpha-2, upper case.</summary>
    public string CountryCode { get; private set; } = string.Empty;

    public int AdultAge { get; private set; } = DefaultAdultAge;

    public bool IsBlocked { get; private set; }

    public bool IsAdult(int birthYear, DateTimeOffset now) => AgePolicy.IsAdult(birthYear, AdultAge, now);
}
