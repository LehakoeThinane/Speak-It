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

    /// <summary>
    /// Child usernames: 3–30 of lower-case letters, digits, '.', '_' and '-'. Never '@', so they can't clash with the
    /// email-style user names of holders and staff (ADR 0007). Upper case is accepted and lower-cased by the handler.
    /// </summary>
    public static IRuleBuilderOptions<T, string> ValidChildUsername<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithErrorCode("identity.username_required")
            .Length(3, 30).WithErrorCode("identity.username_length")
            .Matches("^[A-Za-z0-9._-]+$").WithErrorCode("identity.username_invalid");

    /// <summary>Format only; the "not trivial" rule is the password validator's (one place for PIN rules).</summary>
    public static IRuleBuilderOptions<T, string> ValidPinFormat<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithErrorCode("identity.pin_required")
            .Matches("^[0-9]{6}$").WithErrorCode("identity.pin_must_be_six_digits");

    public static IRuleBuilderOptions<T, int> PlausibleBirthYear<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1900, 2100).WithErrorCode("identity.birth_year_invalid");
}
