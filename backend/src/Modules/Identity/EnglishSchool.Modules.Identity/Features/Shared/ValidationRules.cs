using FluentValidation;

namespace EnglishSchool.Modules.Identity.Features.Shared;

/// <summary>Reusable field rules. Error codes are stable and translated by the front end.</summary>
internal static class ValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithErrorCode("identity.email_required")
            .MaximumLength(254).WithErrorCode("identity.email_invalid")
            .EmailAddress().WithErrorCode("identity.email_invalid");

    /// <summary>Presence and an upper bound only; the full policy is Identity's password validator.</summary>
    public static IRuleBuilderOptions<T, string> PasswordPresent<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithErrorCode("identity.password_required")
            .MaximumLength(128).WithErrorCode("identity.password_too_long");

    public static IRuleBuilderOptions<T, string> ValidDisplayName<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(n => !string.IsNullOrWhiteSpace(n)).WithErrorCode("identity.display_name_required")
            .MaximumLength(50).WithErrorCode("identity.display_name_too_long");

    public static IRuleBuilderOptions<T, string> ValidCountryCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithErrorCode("identity.country_required")
            .Matches("^[A-Za-z]{2}$").WithErrorCode("identity.country_unknown");

    public static IRuleBuilderOptions<T, string> PolicyVersionPresent<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithErrorCode("identity.policy_not_accepted")
            .MaximumLength(20).WithErrorCode("identity.policy_outdated");

    public static IRuleBuilderOptions<T, int> PlausibleBirthYear<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1900, 2100).WithErrorCode("identity.birth_year_invalid");
}
