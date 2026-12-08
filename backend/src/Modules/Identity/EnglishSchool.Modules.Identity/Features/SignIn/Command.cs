namespace EnglishSchool.Modules.Identity.Features.SignIn;

/// <summary>Sign in with email and password (account holders, tutors, admins).</summary>
/// <param name="Email">The sign-in email.</param>
/// <param name="Password">The password.</param>
/// <param name="RememberMe">Keep the session across browser restarts (14 days, sliding).</param>
public sealed record SignInCommand(string Email, string Password, bool RememberMe);

/// <summary>The outcome of the password step.</summary>
/// <param name="TwoFactorRequired">
/// True if the user must now enter an authenticator or recovery code at <c>/auth/sign-in/two-factor</c>;
/// false if they are signed in.
/// </param>
public sealed record SignInResponse(bool TwoFactorRequired);
