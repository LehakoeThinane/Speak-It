using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>
/// When a learner may open an item (D6). Stored as JSON on the item. <see cref="Days"/> is set only for
/// <see cref="UnlockKind.AfterDays"/>. Free-preview items ignore their rule.
/// </summary>
public sealed record UnlockRule
{
    public const int MaxDays = 365;

    private UnlockRule(UnlockKind kind, int? days)
    {
        Kind = kind;
        Days = days;
    }

    public UnlockKind Kind { get; }

    public int? Days { get; }

    public static UnlockRule Always { get; } = new(UnlockKind.Always, null);

    public static UnlockRule AfterPrevious { get; } = new(UnlockKind.AfterPrevious, null);

    /// <summary>Builds a rule from untrusted input: days are required for AfterDays (1–365) and refused otherwise.</summary>
    public static Result<UnlockRule> Create(UnlockKind kind, int? days) => kind switch
    {
        UnlockKind.Always when days is null => Always,
        UnlockKind.AfterPrevious when days is null => AfterPrevious,
        UnlockKind.AfterDays when days is >= 1 and <= MaxDays => new UnlockRule(kind, days),
        _ => CatalogueErrors.UnlockRuleInvalid,
    };
}
