namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// The claim ASP.NET Core Identity adds when a user signs in with a second factor (<c>amr=mfa</c>). Staff policies
/// require it; it survives security-stamp refreshes (see <see cref="SessionSetup"/>).
/// </summary>
internal static class TwoFactorClaim
{
    public const string Type = "amr";
    public const string Value = "mfa";
}
