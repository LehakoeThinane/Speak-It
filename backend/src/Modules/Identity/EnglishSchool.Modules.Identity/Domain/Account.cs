using System.Globalization;
using System.Net;
using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.SharedKernel.Domain;
using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>
/// The paying, consenting unit. Aggregate root for its learners and consent records. Every learner belongs to exactly
/// one account; an adult account holds only its holder, a guardian account holds children.
/// </summary>
public sealed class Account : AggregateRoot
{
    private readonly List<Learner> _learners = [];
    private readonly List<ConsentRecord> _consents = [];

    private Account()
    {
    }

    public Guid HolderUserId { get; private set; }

    public AccountType Type { get; private set; }

    public string CountryCode { get; private set; } = string.Empty;

    /// <summary>BCP 47 language tag, for example "en".</summary>
    public string PreferredLanguage { get; private set; } = "en";

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<Learner> Learners => _learners.AsReadOnly();

    public IReadOnlyCollection<ConsentRecord> Consents => _consents.AsReadOnly();

    /// <summary>
    /// An adult learning for themselves: account + their own learner + privacy-policy consent. Fails if the country is
    /// blocked or the person may be below the country's adult age.
    /// </summary>
    public static Result<Account> CreateAdult(
        Guid holderUserId,
        CountryRule country,
        string displayName,
        int birthYear,
        string policyVersion,
        IPAddress? ipAddress,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(country);

        if (country.IsBlocked)
        {
            return IdentityErrors.CountryBlocked;
        }

        if (!AgePolicy.IsPlausibleBirthYear(birthYear, now))
        {
            return IdentityErrors.BirthYearImplausible;
        }

        if (!country.IsAdult(birthYear, now))
        {
            return IdentityErrors.UnderAdultAge(
                country.AdultAge, AgePolicy.FirstYearCertainlyAdult(birthYear, country.AdultAge));
        }

        var account = New(holderUserId, AccountType.Adult, country, now);
        var learner = account.AddLearner(holderUserId, displayName, birthYear, SignInType.OwnLogin, now);
        account.RecordConsent(learner.Id, holderUserId, ConsentType.PrivacyPolicy, policyVersion, ipAddress, now);
        return account;
    }

    /// <summary>A parent or guardian: account + their own privacy-policy consent. Children are added later.</summary>
    public static Result<Account> CreateGuardian(
        Guid holderUserId, CountryRule country, string policyVersion, IPAddress? ipAddress, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(country);

        if (country.IsBlocked)
        {
            return IdentityErrors.CountryBlocked;
        }

        var account = New(holderUserId, AccountType.Guardian, country, now);
        account.RecordConsent(null, holderUserId, ConsentType.PrivacyPolicy, policyVersion, ipAddress, now);
        return account;
    }

    /// <summary>
    /// Adds a child learner with the guardian's consent. Only guardian accounts can do this, and the child must not
    /// be certainly an adult in the account's country.
    /// </summary>
    public Result<Learner> AddChild(
        Guid childUserId,
        string displayName,
        int birthYear,
        CountryRule country,
        string policyVersion,
        IPAddress? ipAddress,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(country);

        if (Type != AccountType.Guardian)
        {
            return IdentityErrors.NotAGuardian;
        }

        if (!AgePolicy.IsPlausibleBirthYear(birthYear, now))
        {
            return IdentityErrors.BirthYearImplausible;
        }

        if (country.IsAdult(birthYear, now))
        {
            return IdentityErrors.ChildIsAdult;
        }

        var learner = AddLearner(childUserId, displayName, birthYear, SignInType.ChildPin, now);
        RecordConsent(learner.Id, HolderUserId, ConsentType.GuardianConsentForChild, policyVersion, ipAddress, now);
        UpdatedAt = now;
        return learner;
    }

    private static Account New(Guid holderUserId, AccountType type, CountryRule country, DateTimeOffset now)
    {
        var account = new Account
        {
            Id = NewId(),
            HolderUserId = holderUserId,
            Type = type,
            CountryCode = country.CountryCode,
            PreferredLanguage = "en",
            CreatedAt = now,
            UpdatedAt = now,
        };

        account.Raise(new AccountRegistered(
            Guid.CreateVersion7(), now, account.Id, holderUserId, type.ToString(), account.CountryCode, account.PreferredLanguage));
        return account;
    }

    private Learner AddLearner(Guid userId, string displayName, int birthYear, SignInType signInType, DateTimeOffset now)
    {
        var learner = Learner.Create(Id, userId, displayName, birthYear, signInType, now);
        _learners.Add(learner);
        Raise(new LearnerAdded(Guid.CreateVersion7(), now, Id, learner.Id, userId, signInType.ToString()));
        return learner;
    }

    private void RecordConsent(
        Guid? learnerId, Guid givenByUserId, ConsentType type, string policyVersion, IPAddress? ipAddress, DateTimeOffset now)
    {
        var consent = ConsentRecord.Create(Id, learnerId, givenByUserId, type, policyVersion, ipAddress, now);
        _consents.Add(consent);
        Raise(new ConsentGiven(
            Guid.CreateVersion7(), now, Id, learnerId, givenByUserId, type.ToString(), policyVersion));
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"Account {Id} ({Type}, {CountryCode})");
}
