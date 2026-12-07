namespace EnglishSchool.Modules.Identity.Features.AddChild;

/// <summary>A guardian adds a child learner. Giving this is also the guardian's consent for the child.</summary>
/// <param name="DisplayName">How the child is shown (first name is enough), up to 50 characters.</param>
/// <param name="BirthYear">Only the year is stored. Must not make the child an adult in the account's country.</param>
/// <param name="Username">3–30 characters: lower-case letters, digits, '.', '_' or '-'. The child signs in with it.</param>
/// <param name="Pin">Exactly 6 digits, not all the same and not a straight run.</param>
public sealed record AddChildCommand(string DisplayName, int BirthYear, string Username, string Pin);

/// <summary>The new learner.</summary>
/// <param name="Id">Learner ID.</param>
public sealed record AddChildResponse(Guid Id);
