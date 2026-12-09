using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Development-only demo users, documented in the README. Runs at startup when <c>Database:SeedDevelopmentData</c> is
/// true, never in Production (it refuses), and does nothing if the seed admin already exists. Users are created through
/// UserManager and the domain, exactly like real sign-ups, with emails already confirmed.
/// These credentials are deliberately public: they only exist in local databases.
/// </summary>
internal sealed partial class DevelopmentSeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<DevelopmentSeeder> logger) : IHostedService
{
    public const string Password = "Dev-password-2026";
    public const string AdminEmail = "admin@englishschool.local";
    public const string TutorEmail = "tutor@englishschool.local";
    public const string AdultEmail = "adult@englishschool.local";
    public const string GuardianEmail = "guardian@englishschool.local";

    /// <summary>
    /// Development only: the seeded admin and tutor share this authenticator key (two-factor is required for staff).
    /// Add it to any authenticator app as a "time-based" key. Never used outside Development and Testing.
    /// </summary>
    public const string StaffAuthenticatorKey = "DEVSTAFFTWOFACTORKEYDEVSTAFFTWOF";
    public static readonly (string Username, string Name, int BirthYear, string Pin)[] Children =
    [
        ("lerato", "Lerato", 2015, "482915"),
        ("sipho", "Sipho", 2018, "739164"),
    ];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Database:SeedDevelopmentData", defaultValue: false))
        {
            return;
        }

        if (environment.IsProduction())
        {
            throw new InvalidOperationException("Development seed data must never run in Production.");
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var keys = (IUserAuthenticatorKeyStore<ApplicationUser>)scope.ServiceProvider.GetRequiredService<IUserStore<ApplicationUser>>();
        if (await users.FindByEmailAsync(AdminEmail) is not null)
        {
            // Databases seeded before staff two-factor existed: bring the two seeded staff up to date.
            foreach (var email in new[] { AdminEmail, TutorEmail })
            {
                if (await users.FindByEmailAsync(email) is { TwoFactorEnabled: false } existing)
                {
                    await keys.SetAuthenticatorKeyAsync(existing, StaffAuthenticatorKey, cancellationToken);
                    existing.TwoFactorEnabled = true;
                    await users.UpdateAsync(existing);
                }
            }

            return;
        }

        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        var policy = scope.ServiceProvider.GetRequiredService<IOptions<IdentityModuleOptions>>().Value.CurrentPrivacyPolicyVersion;
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        var za = await db.CountryRules.SingleAsync(c => c.CountryCode == "ZA", cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var (email, role) in new[] { (AdminEmail, Roles.Admin), (TutorEmail, Roles.Tutor) })
        {
            var staff = EmailUser(email, UserKind.Staff, now);
            staff.TwoFactorEnabled = true;
            await CreateAsync(users, staff, Password, role);
            await keys.SetAuthenticatorKeyAsync(staff, StaffAuthenticatorKey, cancellationToken);
            await users.UpdateAsync(staff);
        }

        var adult = EmailUser(AdultEmail, UserKind.Holder, now);
        await CreateAsync(users, adult, Password, Roles.AccountHolder, Roles.Learner);
        db.Accounts.Add(Account.CreateAdult(adult.Id, za, "Thandi (demo adult)", 1990, policy, null, now).Value);

        var guardian = EmailUser(GuardianEmail, UserKind.Holder, now);
        await CreateAsync(users, guardian, Password, Roles.AccountHolder);
        var family = Account.CreateGuardian(guardian.Id, za, policy, null, now).Value;
        foreach (var (username, name, birthYear, pin) in Children)
        {
            var child = new ApplicationUser { Id = Guid.CreateVersion7(), Kind = UserKind.Child, UserName = username, CreatedAt = now };
            await CreateAsync(users, child, pin, Roles.Learner);
            var added = family.AddChild(child.Id, name, birthYear, za, policy, null, now);
            if (added.IsFailure)
            {
                throw new InvalidOperationException($"Seeding child {username} failed: {added.Error.Code}");
            }
        }

        db.Accounts.Add(family);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        LogSeeded(logger);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static ApplicationUser EmailUser(string email, UserKind kind, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), Kind = kind, UserName = email, Email = email, EmailConfirmed = true, CreatedAt = now,
    };

    private static async Task CreateAsync(UserManager<ApplicationUser> users, ApplicationUser user, string password, params string[] roles)
    {
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException($"Seeding {user.UserName} failed: {string.Join(", ", created.Errors.Select(e => e.Code))}");
        }

        await users.AddToRolesAsync(user, roles);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed data created (see README for the logins)")]
    private static partial void LogSeeded(ILogger logger);
}
