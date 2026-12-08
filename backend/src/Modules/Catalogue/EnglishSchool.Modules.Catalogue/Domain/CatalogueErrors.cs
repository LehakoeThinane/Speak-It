using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>Expected failures in Catalogue. Codes are stable; the front end translates them.</summary>
public static class CatalogueErrors
{
    public static readonly Error SlugInvalid = Error.Validation(
        "catalogue.slug_invalid",
        "Use lower-case letters, digits and single hyphens.",
        new Dictionary<string, string[]> { ["slug"] = ["catalogue.slug_invalid"] });

    public static readonly Error UnlockRuleInvalid = Error.Validation(
        "catalogue.unlock_rule_invalid",
        $"AfterDays needs 1 to {UnlockRule.MaxDays} days; other rules take no days.",
        new Dictionary<string, string[]> { ["unlockRule"] = ["catalogue.unlock_rule_invalid"] });

    public static Error FieldNotForType(string field, LessonItemType type) => Error.Validation(
        "catalogue.field_not_for_type",
        $"'{field}' does not apply to {type} items.",
        new Dictionary<string, string[]> { [field] = ["catalogue.field_not_for_type"] });

    public static readonly Error VersionNotEditable = Error.Conflict(
        "catalogue.version_not_editable", "Only a draft version can be changed.");

    public static readonly Error VersionNotDraft = Error.Conflict(
        "catalogue.version_not_draft", "Only a draft version can be submitted for review.");

    public static readonly Error VersionNotInReview = Error.Conflict(
        "catalogue.version_not_in_review", "Only a version in review can be published or returned.");

    public static readonly Error VersionNotPublished = Error.Conflict(
        "catalogue.version_not_published", "Only a published version can be retired or copied.");

    public static readonly Error SecondReviewerRequired = Error.Forbidden(
        "catalogue.second_reviewer_required", "Another admin must review this version.");

    public static readonly Error ReturnCommentRequired = Error.Validation(
        "catalogue.return_comment_required",
        "Say what needs to change.",
        new Dictionary<string, string[]> { ["comment"] = ["catalogue.return_comment_required"] });

    public static readonly Error ModuleNotFound = Error.NotFound(
        "catalogue.module_not_found", "No such module in this version.");

    public static readonly Error ItemNotFound = Error.NotFound(
        "catalogue.item_not_found", "No such item in this version.");

    public static readonly Error OrderMismatch = Error.Validation(
        "catalogue.order_mismatch",
        "The new order must list every current entry exactly once.",
        new Dictionary<string, string[]> { ["order"] = ["catalogue.order_mismatch"] });

    /// <summary>
    /// The version can't go to review. <paramref name="problems"/> maps a target ("version", or a module or item id)
    /// to problem codes, so the builder can point at each one.
    /// </summary>
    public static Error VersionIncomplete(IReadOnlyDictionary<string, string[]> problems) => Error.Validation(
        "catalogue.version_incomplete", "The version is not ready for review.", problems);

    // Problem codes used inside VersionIncomplete.
    public const string NoModules = "catalogue.no_modules";
    public const string ModuleEmpty = "catalogue.module_empty";
    public const string VideoMissing = "catalogue.video_missing";
    public const string ReadingEmpty = "catalogue.reading_empty";
    public const string NoPreviousItem = "catalogue.unlock_no_previous";
}
