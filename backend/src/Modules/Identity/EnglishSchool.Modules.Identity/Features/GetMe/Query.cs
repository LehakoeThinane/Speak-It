namespace EnglishSchool.Modules.Identity.Features.GetMe;

/// <summary>The signed-in session, as the front end needs it.</summary>
/// <param name="User">Who is signed in.</param>
/// <param name="Account">Their account; null for staff. For a child, the guardian's account.</param>
/// <param name="Learners">
/// For a guardian: their children. For an adult: themselves. For a child: only themselves. For staff: empty.
/// </param>
/// <param name="Roles">Role names.</param>
public sealed record MeResponse(MeUser User, MeAccount? Account, IReadOnlyList<MeLearner> Learners, IReadOnlyList<string> Roles);

/// <summary>The signed-in user.</summary>
/// <param name="Id">User ID.</param>
/// <param name="Kind">"Holder", "Child" or "Staff".</param>
/// <param name="Email">Email; null for children.</param>
/// <param name="UserName">Sign-in name (the email for email users).</param>
/// <param name="TwoFactorEnabled">Whether the user has two-factor sign-in on.</param>
/// <param name="TwoFactorSession">
/// Whether this session was signed in with two-factor. Staff need it for every staff feature; a staff member
/// without it should be sent to two-factor set-up.
/// </param>
public sealed record MeUser(Guid Id, string Kind, string? Email, string UserName, bool TwoFactorEnabled, bool TwoFactorSession);

/// <summary>The account the user belongs to.</summary>
/// <param name="Id">Account ID.</param>
/// <param name="Type">"Adult" or "Guardian".</param>
/// <param name="CountryCode">ISO 3166-1 alpha-2.</param>
/// <param name="PreferredLanguage">BCP 47 language tag.</param>
public sealed record MeAccount(Guid Id, string Type, string CountryCode, string PreferredLanguage);

/// <summary>A learner on the account.</summary>
/// <param name="Id">Learner ID.</param>
/// <param name="DisplayName">How the learner is shown.</param>
/// <param name="BirthYear">Birth year.</param>
/// <param name="IsMinor">Computed from birth year and the account's country rule.</param>
/// <param name="SignInType">"OwnLogin" or "ChildPin".</param>
/// <param name="Username">The child's sign-in username; null for an adult learner.</param>
public sealed record MeLearner(Guid Id, string DisplayName, int BirthYear, bool IsMinor, string SignInType, string? Username);
