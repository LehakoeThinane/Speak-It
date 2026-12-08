using System.ComponentModel.DataAnnotations;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>Bound from <c>Identity</c>. Product settings, not secrets.</summary>
public sealed class IdentityModuleOptions
{
    public const string Section = "Identity";

    /// <summary>
    /// The privacy policy version users must accept now. Sign-ups that accepted an older version are rejected, so the
    /// front end shows the current policy. A new version will also ask existing users again (later stage).
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string CurrentPrivacyPolicyVersion { get; set; } = "2026-12";

    /// <summary>Shown as the account's issuer in authenticator apps (the product name lives in config, not code).</summary>
    [Required]
    [MaxLength(50)]
    public string AuthenticatorIssuer { get; set; } = "EnglishSchool";
}
