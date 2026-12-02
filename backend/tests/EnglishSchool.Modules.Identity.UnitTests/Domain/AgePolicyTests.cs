using EnglishSchool.Modules.Identity.Domain;

namespace EnglishSchool.Modules.Identity.UnitTests.Domain;

public sealed class AgePolicyTests
{
    private static readonly DateTimeOffset MidDecember2026 = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NewYear2027 = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(2008, 17)] // could be 17 or 18 in 2026: treated as 17
    [InlineData(2007, 18)]
    [InlineData(1990, 35)]
    [InlineData(2026, -1)]
    public void Youngest_possible_age_is_year_difference_minus_one(int birthYear, int expected)
    {
        AgePolicy.YoungestPossibleAge(birthYear, MidDecember2026).ShouldBe(expected);
    }

    [Fact]
    public void Born_in_the_edge_year_is_not_an_adult_until_january()
    {
        AgePolicy.IsAdult(2008, 18, MidDecember2026).ShouldBeFalse();
        AgePolicy.IsAdult(2008, 18, NewYear2027).ShouldBeTrue();
        AgePolicy.FirstYearCertainlyAdult(2008, 18).ShouldBe(2027);
    }

    [Fact]
    public void One_year_older_is_an_adult_now()
    {
        AgePolicy.IsAdult(2007, 18, MidDecember2026).ShouldBeTrue();
    }

    [Fact]
    public void Adult_age_comes_from_the_country()
    {
        // A country with adult age 20: born 2006 is at least 19 in 2026.
        AgePolicy.IsAdult(2006, 20, MidDecember2026).ShouldBeFalse();
        AgePolicy.IsAdult(2005, 20, MidDecember2026).ShouldBeTrue();
    }

    [Fact]
    public void Uses_the_utc_year()
    {
        // 31 Dec 23:30 at UTC-2 is already 1 Jan in UTC.
        var lateNewYearsEveInBrazil = new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.FromHours(-2));

        AgePolicy.IsAdult(2008, 18, lateNewYearsEveInBrazil).ShouldBeTrue();
    }

    [Theory]
    [InlineData(2026, true)]
    [InlineData(1906, true)]
    [InlineData(1905, false)]
    [InlineData(2027, false)]
    public void Birth_year_must_be_plausible(int birthYear, bool expected)
    {
        AgePolicy.IsPlausibleBirthYear(birthYear, MidDecember2026).ShouldBe(expected);
    }
}
