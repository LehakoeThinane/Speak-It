namespace EnglishSchool.Modules.Identity.Domain;

/// <summary>What kind of person a user is. Decides the password rule and the sign-in path.</summary>
public enum UserKind
{
    /// <summary>Account holder (adult learner or guardian). Signs in with email and password.</summary>
    Holder = 0,

    /// <summary>Child learner. Signs in with a username and a 6-digit PIN; has no email.</summary>
    Child = 1,

    /// <summary>Tutor or admin. Signs in with email and password.</summary>
    Staff = 2,
}

public enum AccountType
{
    /// <summary>An adult learning for themselves. Holds exactly one learner: the holder.</summary>
    Adult = 0,

    /// <summary>A parent or guardian. Holds their children as learners.</summary>
    Guardian = 1,
}

public enum SignInType
{
    OwnLogin = 0,
    ChildPin = 1,
}

public enum ConsentType
{
    /// <summary>The account holder accepted the privacy policy for themselves.</summary>
    PrivacyPolicy = 0,

    /// <summary>A guardian consented to their child using the platform.</summary>
    GuardianConsentForChild = 1,
}

/// <summary>The roles in the system.</summary>
public static class Roles
{
    public const string AccountHolder = nameof(AccountHolder);
    public const string Learner = nameof(Learner);
    public const string Tutor = nameof(Tutor);
    public const string Admin = nameof(Admin);
}
