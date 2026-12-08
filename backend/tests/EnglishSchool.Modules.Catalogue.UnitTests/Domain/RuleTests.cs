using EnglishSchool.Modules.Catalogue.Domain;

namespace EnglishSchool.Modules.Catalogue.UnitTests.Domain;

public sealed class UnlockRuleTests
{
    [Theory]
    [InlineData(UnlockKind.Always, null)]
    [InlineData(UnlockKind.AfterPrevious, null)]
    [InlineData(UnlockKind.AfterDays, 1)]
    [InlineData(UnlockKind.AfterDays, 7)]
    [InlineData(UnlockKind.AfterDays, UnlockRule.MaxDays)]
    public void Valid_rules_are_created(UnlockKind kind, int? days)
    {
        var rule = UnlockRule.Create(kind, days).Value;

        rule.Kind.ShouldBe(kind);
        rule.Days.ShouldBe(days);
    }

    [Theory]
    [InlineData(UnlockKind.Always, 3)]
    [InlineData(UnlockKind.AfterPrevious, 1)]
    [InlineData(UnlockKind.AfterDays, null)]
    [InlineData(UnlockKind.AfterDays, 0)]
    [InlineData(UnlockKind.AfterDays, -1)]
    [InlineData(UnlockKind.AfterDays, UnlockRule.MaxDays + 1)]
    [InlineData((UnlockKind)99, null)]
    public void Invalid_rules_are_refused(UnlockKind kind, int? days)
    {
        UnlockRule.Create(kind, days).Error.ShouldBe(CatalogueErrors.UnlockRuleInvalid);
    }

    [Fact]
    public void Rules_compare_by_value()
    {
        UnlockRule.Create(UnlockKind.AfterDays, 7).Value.ShouldBe(UnlockRule.Create(UnlockKind.AfterDays, 7).Value);
        UnlockRule.Create(UnlockKind.Always, null).Value.ShouldBeSameAs(UnlockRule.Always);
    }
}

public sealed class CourseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("everyday-english")]
    [InlineData("a1")]
    [InlineData("kids-a1-2027")]
    public void Valid_slugs_are_accepted(string slug)
    {
        var course = Course.Create(Guid.CreateVersion7(), CefrLevel.A1, slug, "  Title  ", " Summary ", Now).Value;

        course.Slug.ShouldBe(slug);
        course.Title.ShouldBe("Title");
        course.Summary.ShouldBe("Summary");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Everyday")]
    [InlineData("two  words")]
    [InlineData("-start")]
    [InlineData("end-")]
    [InlineData("double--hyphen")]
    [InlineData("café")]
    public void Invalid_slugs_are_refused(string slug)
    {
        Course.Create(Guid.CreateVersion7(), CefrLevel.A1, slug, "Title", "", Now).Error.ShouldBe(CatalogueErrors.SlugInvalid);
    }

    [Fact]
    public void Slugs_longer_than_the_limit_are_refused()
    {
        Course.IsValidSlug(new string('a', Course.SlugMaxLength)).ShouldBeTrue();
        Course.IsValidSlug(new string('a', Course.SlugMaxLength + 1)).ShouldBeFalse();
    }
}
