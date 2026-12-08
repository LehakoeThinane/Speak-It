namespace EnglishSchool.SharedKernel.Endpoints;

/// <summary>
/// Authorisation policy names shared by all modules. Identity registers them (it owns roles and two-factor), so
/// other modules can require them without referencing Identity.
/// </summary>
public static class AuthPolicies
{
    /// <summary>Staff with the Admin role (and, from Stage 2 step 2, two-factor sign-in).</summary>
    public const string Admin = "admin";

    /// <summary>Any staff member: Admin or Tutor (and, from Stage 2 step 2, two-factor sign-in).</summary>
    public const string Staff = "staff";
}
