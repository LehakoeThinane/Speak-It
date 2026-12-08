using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.SharedKernel.Audit;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Creates the first admin from the command line (<c>dotnet run -- seed-admin you@example.com</c>), never from code
/// or configuration. The admin is created like an invited staff member (no password) and the caller gets the
/// invitation link to open; nothing is emailed, because the outbox only delivers while the app runs.
/// </summary>
public static class StaffSeeding
{
    /// <summary>Returns the invitation token, or null if the email already belongs to a user.</summary>
    public static async Task<EmailConfirmationToken?> SeedAdminAsync(
        IServiceProvider services, string email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();

        email = email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return null;
        }

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            Kind = UserKind.Staff,
            UserName = email,
            Email = email,
            CreatedAt = now,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var created = await userManager.CreateAsync(user);
        var roles = created.Succeeded ? await userManager.AddToRoleAsync(user, Roles.Admin) : created;
        if (!roles.Succeeded)
        {
            throw new InvalidOperationException($"Creating the admin failed: {roles}");
        }

        db.Set<AuditEntry>().Add(AuditEntry.Create(null, "staff.admin_seeded", "user", user.Id, null, now));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await scope.ServiceProvider.GetRequiredService<IIdentityModule>()
            .CreateStaffInvitationTokenAsync(user.Id, cancellationToken);
    }
}
