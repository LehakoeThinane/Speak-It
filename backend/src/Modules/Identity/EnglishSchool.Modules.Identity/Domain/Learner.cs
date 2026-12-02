using EnglishSchool.SharedKernel;
using EnglishSchool.SharedKernel.Domain;

namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>Someone who learns. Belongs to one account and has its own Identity user (the holder's, for an adult).</summary>
public sealed class Learner : Entity
{
    private Learner()
    {
    }

    public Guid AccountId { get; private set; }

    public Guid UserId { get; private set; }

    [PersonalData]
    public string DisplayName { get; private set; } = string.Empty;

    public int BirthYear { get; private set; }

    public SignInType SignInType { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Computed, never stored, so it can't go out of date (ADR 0008).</summary>
    public bool IsMinorIn(CountryRule country, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(country);
        return !country.IsAdult(BirthYear, now);
    }

    internal static Learner Create(
        Guid accountId, Guid userId, string displayName, int birthYear, SignInType signInType, DateTimeOffset now) =>
        new()
        {
            Id = NewId(),
            AccountId = accountId,
            UserId = userId,
            DisplayName = displayName.Trim(),
            BirthYear = birthYear,
            SignInType = signInType,
            CreatedAt = now,
            UpdatedAt = now,
        };
}
