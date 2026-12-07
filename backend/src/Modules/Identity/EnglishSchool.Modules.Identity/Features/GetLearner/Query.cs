namespace EnglishSchool.Modules.Identity.Features.GetLearner;

/// <summary>One learner on the caller's account.</summary>
/// <param name="Id">Learner ID.</param>
/// <param name="DisplayName">How the learner is shown.</param>
/// <param name="BirthYear">Birth year.</param>
/// <param name="IsMinor">Computed from birth year and the account's country rule.</param>
/// <param name="SignInType">"OwnLogin" or "ChildPin".</param>
/// <param name="Username">The child's sign-in username; null for an adult learner.</param>
/// <param name="CreatedAt">When the learner was added (UTC).</param>
public sealed record LearnerResponse(
    Guid Id, string DisplayName, int BirthYear, bool IsMinor, string SignInType, string? Username, DateTimeOffset CreatedAt);
