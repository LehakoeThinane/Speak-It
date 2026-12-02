using EnglishSchool.Modules.Identity.Features.ConfirmEmail;
using EnglishSchool.Modules.Identity.Features.RegisterAdult;
using EnglishSchool.Modules.Identity.Features.RegisterGuardian;
using EnglishSchool.Modules.Identity.Features.ResendConfirmation;
using FluentValidation;

namespace EnglishSchool.Modules.Identity.UnitTests.Features;

public sealed class RegistrationValidatorTests
{
    private static readonly RegisterAdultCommand ValidAdult =
        new("a@example.com", "correct horse battery", "Thandi", 1990, "ZA", "2026-12");

    [Fact]
    public void Valid_adult_command_passes()
    {
        new RegisterAdultValidator().Validate(ValidAdult).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("", "identity.email_required")]
    [InlineData("no-at-sign", "identity.email_invalid")]
    public void Bad_email_gives_a_stable_code(string email, string code)
    {
        CodesFor(new RegisterAdultValidator(), ValidAdult with { Email = email }, "Email").ShouldContain(code);
    }

    [Fact]
    public void Overlong_email_is_rejected()
    {
        var email = new string('a', 250) + "@x.io";

        CodesFor(new RegisterAdultValidator(), ValidAdult with { Email = email }, "Email").ShouldContain("identity.email_invalid");
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    public void Blank_display_name_is_rejected(string name)
    {
        CodesFor(new RegisterAdultValidator(), ValidAdult with { DisplayName = name }, "DisplayName")
            .ShouldContain("identity.display_name_required");
    }

    [Fact]
    public void Display_name_over_50_characters_is_rejected()
    {
        CodesFor(new RegisterAdultValidator(), ValidAdult with { DisplayName = new string('x', 51) }, "DisplayName")
            .ShouldContain("identity.display_name_too_long");
    }

    [Theory]
    [InlineData("Z")]
    [InlineData("ZAF")]
    [InlineData("1A")]
    public void Country_must_be_two_letters(string code)
    {
        CodesFor(new RegisterAdultValidator(), ValidAdult with { CountryCode = code }, "CountryCode")
            .ShouldContain("identity.country_unknown");
    }

    [Fact]
    public void Password_over_128_characters_is_rejected()
    {
        CodesFor(new RegisterAdultValidator(), ValidAdult with { Password = new string('p', 129) }, "Password")
            .ShouldContain("identity.password_too_long");
    }

    [Fact]
    public void Missing_policy_version_means_not_accepted()
    {
        CodesFor(new RegisterAdultValidator(), ValidAdult with { PrivacyPolicyVersion = "" }, "PrivacyPolicyVersion")
            .ShouldContain("identity.policy_not_accepted");
    }

    [Fact]
    public void Guardian_validator_checks_the_same_shared_fields()
    {
        var result = new RegisterGuardianValidator().Validate(new RegisterGuardianCommand("bad", "", "ZZZ", ""));

        result.Errors.Select(e => e.PropertyName).Distinct()
            .ShouldBe(["Email", "Password", "CountryCode", "PrivacyPolicyVersion"], ignoreOrder: true);
    }

    [Fact]
    public void Confirm_email_requires_user_and_token()
    {
        var result = new ConfirmEmailValidator().Validate(new ConfirmEmailCommand(Guid.Empty, ""));

        result.Errors.ShouldAllBe(e => e.ErrorCode == "identity.confirmation_invalid");
        result.Errors.Count.ShouldBe(2);
    }

    [Fact]
    public void Resend_requires_a_valid_email()
    {
        new ResendConfirmationValidator().Validate(new ResendConfirmationCommand("x")).IsValid.ShouldBeFalse();
        new ResendConfirmationValidator().Validate(new ResendConfirmationCommand("a@b.co")).IsValid.ShouldBeTrue();
    }

    private static string[] CodesFor<T>(AbstractValidator<T> validator, T command, string property) =>
        validator.Validate(command).Errors.Where(e => e.PropertyName == property).Select(e => e.ErrorCode).ToArray();
}
