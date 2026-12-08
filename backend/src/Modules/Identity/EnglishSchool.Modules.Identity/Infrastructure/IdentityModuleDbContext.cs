using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Identity's data, in the <c>identity</c> schema. Accounts, learners and consents are filtered to the caller's
/// account by default (fails closed when there is no account); see <see cref="ICurrentAccount"/>.
/// </summary>
public sealed class IdentityModuleDbContext(
    DbContextOptions<IdentityModuleDbContext> options,
    ICurrentAccount currentAccount)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public const string Schema = "identity";

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Learner> Learners => Set<Learner>();

    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();

    public DbSet<CountryRule> CountryRules => Set<CountryRule>();

    /// <summary>Read by the query filters; EF evaluates it per query, for this context instance.</summary>
    private Guid? CurrentAccountId => currentAccount.AccountId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema(Schema);
        IdentityTables.Configure(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(IdentityModuleDbContext).Assembly);

        builder.Entity<Account>().HasQueryFilter(a => CurrentAccountId != null && a.Id == CurrentAccountId);
        builder.Entity<Learner>().HasQueryFilter(l => CurrentAccountId != null && l.AccountId == CurrentAccountId);
        builder.Entity<ConsentRecord>().HasQueryFilter(c => CurrentAccountId != null && c.AccountId == CurrentAccountId);

        builder.AddOutbox();
        builder.AddAuditLog();
    }
}

/// <summary>EF Core options shared by the running app and the design-time factory.</summary>
internal static class IdentityDbOptions
{
    public static DbContextOptionsBuilder UseIdentityDatabase(this DbContextOptionsBuilder builder, string connectionString) =>
        builder
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", IdentityModuleDbContext.Schema))
            .UseSnakeCaseNamingConvention();
}
