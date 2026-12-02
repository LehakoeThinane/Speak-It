using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Every person who can sign in: account holders and staff (user name = email) and children (user name chosen by the
/// guardian, no email). Kept in Infrastructure because it derives from ASP.NET Core Identity.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public UserKind Kind { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
