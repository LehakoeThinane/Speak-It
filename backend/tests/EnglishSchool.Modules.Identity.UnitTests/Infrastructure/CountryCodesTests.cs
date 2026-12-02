using EnglishSchool.Modules.Identity.Infrastructure;

namespace EnglishSchool.Modules.Identity.UnitTests.Infrastructure;

public sealed class CountryCodesTests
{
    [Fact]
    public void Contains_all_249_iso_codes_once()
    {
        CountryCodes.All.Count.ShouldBe(249);
        CountryCodes.All.Distinct().Count().ShouldBe(249);
    }

    [Fact]
    public void Codes_are_two_upper_case_letters()
    {
        CountryCodes.All.ShouldAllBe(c => c.Length == 2 && char.IsAsciiLetterUpper(c[0]) && char.IsAsciiLetterUpper(c[1]));
    }

    [Theory]
    [InlineData("ZA")]
    [InlineData("GB")]
    [InlineData("US")]
    [InlineData("IN")]
    [InlineData("CN")]
    [InlineData("BR")]
    public void Includes_key_markets(string code)
    {
        CountryCodes.All.ShouldContain(code);
    }
}
