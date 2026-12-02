using System.Net;
using EnglishSchool.SharedKernel;
using EnglishSchool.SharedKernel.Domain;

namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>
/// Append-only record of consent: who gave it, for whom, to which policy version, when and from where.
/// <see cref="LearnerId"/> is null when the account holder consents for themselves without being a learner (a guardian).
/// </summary>
public sealed class ConsentRecord : Entity
{
    private ConsentRecord()
    {
    }

    public Guid AccountId { get; private set; }

    public Guid? LearnerId { get; private set; }

    public Guid GivenByUserId { get; private set; }

    public ConsentType ConsentType { get; private set; }

    public string PolicyVersion { get; private set; } = string.Empty;

    public DateTimeOffset GivenAt { get; private set; }

    [PersonalData]
    public IPAddress? IpAddress { get; private set; }

    internal static ConsentRecord Create(
        Guid accountId,
        Guid? learnerId,
        Guid givenByUserId,
        ConsentType consentType,
        string policyVersion,
        IPAddress? ipAddress,
        DateTimeOffset now) =>
        new()
        {
            Id = NewId(),
            AccountId = accountId,
            LearnerId = learnerId,
            GivenByUserId = givenByUserId,
            ConsentType = consentType,
            PolicyVersion = policyVersion,
            GivenAt = now,
            IpAddress = ipAddress,
        };
}
