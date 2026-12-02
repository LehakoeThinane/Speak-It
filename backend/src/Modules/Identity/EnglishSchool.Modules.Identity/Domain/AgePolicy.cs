namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>
/// Age rules (ADR 0008). Only the birth year is stored, so we use the youngest age the person could be:
/// someone born in 2008 is 17 or 18 during 2026, and is treated as 17.
/// </summary>
public static class AgePolicy
{
    /// <summary>Oldest birth year we accept, counted back from the current year.</summary>
    public const int MaxAge = 120;

    public static int YoungestPossibleAge(int birthYear, DateTimeOffset now) => now.UtcDateTime.Year - birthYear - 1;

    public static bool IsAdult(int birthYear, int adultAge, DateTimeOffset now) =>
        YoungestPossibleAge(birthYear, now) >= adultAge;

    /// <summary>The first year in which a person born in <paramref name="birthYear"/> is certainly an adult.</summary>
    public static int FirstYearCertainlyAdult(int birthYear, int adultAge) => birthYear + adultAge + 1;

    public static bool IsPlausibleBirthYear(int birthYear, DateTimeOffset now)
    {
        var year = now.UtcDateTime.Year;
        return birthYear <= year && birthYear >= year - MaxAge;
    }
}
