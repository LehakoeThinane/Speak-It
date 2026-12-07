using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>Expected failures in Identity. Codes are stable; the front end translates them.</summary>
public static class IdentityErrors
{
    public static Error UnderAdultAge(int adultAge, int canSignUpFromYear) => Error.Validation(
        "identity.under_adult_age",
        $"Must be at least {adultAge}. Because only the birth year is known, self sign-up opens in January {canSignUpFromYear}; a guardian can sign up now.",
        new Dictionary<string, string[]> { ["birthYear"] = ["identity.under_adult_age"] });

    public static readonly Error CountryUnknown = Error.Validation(
        "identity.country_unknown",
        "Unknown country code.",
        new Dictionary<string, string[]> { ["countryCode"] = ["identity.country_unknown"] });

    public static readonly Error CountryBlocked = Error.Validation(
        "identity.country_blocked",
        "Sign-up is not available in this country.",
        new Dictionary<string, string[]> { ["countryCode"] = ["identity.country_blocked"] });

    public static readonly Error NotAGuardian = Error.Forbidden(
        "identity.not_guardian", "Only guardian accounts can add child learners.");

    public static readonly Error ChildIsAdult = Error.Validation(
        "identity.child_is_adult",
        "This birth year means the learner is an adult; they should create their own account.",
        new Dictionary<string, string[]> { ["birthYear"] = ["identity.child_is_adult"] });

    public static readonly Error BirthYearImplausible = Error.Validation(
        "identity.birth_year_invalid",
        "Birth year is not plausible.",
        new Dictionary<string, string[]> { ["birthYear"] = ["identity.birth_year_invalid"] });

    public static readonly Error LearnerNotFound = Error.NotFound("identity.learner_not_found", "Learner not found.");

    public static readonly Error UsernameTaken = Error.Conflict(
        "identity.username_taken", "That username is already in use. Please choose another.") with
    {
        Fields = new Dictionary<string, string[]> { ["username"] = ["identity.username_taken"] },
    };

    public static readonly Error NotAChildLearner = Error.Validation(
        "identity.not_child_learner", "Only child learners have a PIN.");
}
