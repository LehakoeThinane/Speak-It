namespace EnglishSchool.Modules.Identity.Features.SignIn;

/// <summary>Sign in with email and password (account holders, tutors, admins).</summary>
/// <param name="Email">The sign-in email.</param>
/// <param name="Password">The password.</param>
/// <param name="RememberMe">Keep the session across browser restarts (14 days, sliding).</param>
public sealed record SignInCommand(string Email, string Password, bool RememberMe);
