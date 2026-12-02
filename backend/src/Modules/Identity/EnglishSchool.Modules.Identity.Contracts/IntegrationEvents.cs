using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.Modules.Identity.Contracts;

// Integration events published by Identity. They carry IDs and facts only: no names, emails, tokens or passwords.
// Enum-like values are strings so other modules never depend on Identity's internal types.

/// <summary>A new adult or guardian account was created. <see cref="AccountType"/> is "Adult" or "Guardian".</summary>
public sealed record AccountRegistered(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid AccountId,
    Guid HolderUserId,
    string AccountType,
    string CountryCode,
    string PreferredLanguage) : IIntegrationEvent;

/// <summary>A learner joined an account. <see cref="SignInType"/> is "OwnLogin" or "ChildPin".</summary>
public sealed record LearnerAdded(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid AccountId,
    Guid LearnerId,
    Guid UserId,
    string SignInType) : IIntegrationEvent;

/// <summary>
/// Consent was recorded. <see cref="LearnerId"/> is null for the account holder's own consent.
/// <see cref="ConsentType"/> is "PrivacyPolicy" or "GuardianConsentForChild".
/// </summary>
public sealed record ConsentGiven(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid AccountId,
    Guid? LearnerId,
    Guid GivenByUserId,
    string ConsentType,
    string PolicyVersion) : IIntegrationEvent;
