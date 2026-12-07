using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnglishSchool.Modules.Identity.Infrastructure;

internal static class IdentitySetup
{
    /// <summary>
    /// ASP.NET Core Identity on our DbContext. Password policy follows OWASP ASVS / NIST 800-63B: at least 12
    /// characters, no composition rules (children use PINs instead, see <see cref="KindAwarePasswordValidator"/>).
    /// Lockout: 5 failures → 15 minutes, for every user (CLAUDE.md, settled decision 4).
    /// Email confirmation is enforced at sign-in for email users only, so it is not switched on globally.
    /// </summary>
    public static IServiceCollection AddIdentityStores(this IServiceCollection services)
    {
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = false; // children have no email; a filtered unique index covers the rest
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 4;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;

                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityModuleDbContext>()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<AccountClaimsFactory>()
            .AddDefaultTokenProviders();

        // One validator that knows about children; replaces Identity's default.
        services.RemoveAll<IPasswordValidator<ApplicationUser>>();
        services.AddScoped<IPasswordValidator<ApplicationUser>, KindAwarePasswordValidator>();

        return services;
    }

    /// <summary>Maps Identity's error codes to our stable, translatable codes.</summary>
    public static Dictionary<string, string[]> ToFieldErrors(IEnumerable<IdentityError> errors, string field) =>
        new() { [field] = errors.Select(e => CodeFor(e.Code)).Distinct().ToArray() };

    private static string CodeFor(string identityCode) => identityCode switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort) => "identity.password_too_short",
        nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "identity.password_too_simple",
        KindAwarePasswordValidator.PinLengthCode => "identity.pin_must_be_six_digits",
        KindAwarePasswordValidator.PinTrivialCode => "identity.pin_too_simple",
        nameof(IdentityErrorDescriber.InvalidUserName) => "identity.username_invalid",
        _ => "identity.password_invalid",
    };

    public static bool IsDuplicate(IdentityResult result) =>
        result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateUserName)
            or nameof(IdentityErrorDescriber.DuplicateEmail));

    public static ApplicationUser NewHolder(string email, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Kind = UserKind.Holder,
        UserName = email,
        Email = email,
        CreatedAt = now,
    };
}
