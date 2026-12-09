using EnglishSchool.Modules.Enrolment.Domain;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnglishSchool.Modules.Enrolment.Infrastructure;

/// <summary>
/// Enrolment's data, in the <c>enrolment</c> schema. Enrolments are account data, so they are filtered to the
/// caller's account by default (fail closed: no account, no rows). The timer and other modules' lookups say so with
/// <c>IgnoreQueryFilters()</c>.
/// </summary>
public sealed class EnrolmentModuleDbContext(DbContextOptions<EnrolmentModuleDbContext> options, ICurrentAccount currentAccount)
    : DbContext(options)
{
    public const string Schema = "enrolment";

    public DbSet<Domain.Enrolment> Enrolments => Set<Domain.Enrolment>();

    public DbSet<TrialClaim> TrialClaims => Set<TrialClaim>();

    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    private Guid? CurrentAccountId => currentAccount.AccountId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Domain.Enrolment>(b =>
        {
            b.ToTable("enrolments");
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(e => e.RowVersion).IsRowVersion(); // PostgreSQL's xmin
            b.Ignore(e => e.IsOpen);
            b.Ignore(e => e.DomainEvents);

            // One open enrolment per learner and course; ended ones stay as history.
            b.HasIndex(e => new { e.LearnerId, e.CourseId }).IsUnique().HasFilter("status <> 'Ended'")
                .HasDatabaseName("ux_enrolments_open_learner_course");
            b.HasIndex(e => e.AccountId);
            b.HasIndex(e => e.LearnerUserId);
            b.HasIndex(e => e.TrialEndsAt).HasFilter("status = 'Trial'").HasDatabaseName("ix_enrolments_trial_ends_at");

            b.HasQueryFilter(e => CurrentAccountId != null && e.AccountId == CurrentAccountId);
        });

        modelBuilder.Entity<TrialClaim>(b =>
        {
            b.ToTable("trial_claims");
            b.HasKey(c => c.HolderUserId);
            b.Property(c => c.HolderUserId).ValueGeneratedNever();
        });

        modelBuilder.AddOutbox();
        modelBuilder.AddAuditLog();
    }
}

internal static class EnrolmentDbOptions
{
    public static DbContextOptionsBuilder UseEnrolmentDatabase(this DbContextOptionsBuilder builder, string connectionString) =>
        builder
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", EnrolmentModuleDbContext.Schema))
            .UseSnakeCaseNamingConvention();
}

/// <summary>Lets <c>dotnet ef</c> build the context without the app (migrations only; never connects).</summary>
internal sealed class EnrolmentDesignTimeFactory : IDesignTimeDbContextFactory<EnrolmentModuleDbContext>
{
    public EnrolmentModuleDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<EnrolmentModuleDbContext>();
        builder.UseEnrolmentDatabase("Host=localhost;Database=englishschool_design_time");
        return new EnrolmentModuleDbContext(builder.Options, new NoAccount());
    }

    private sealed class NoAccount : ICurrentAccount
    {
        public Guid? UserId => null;

        public Guid? AccountId => null;
    }
}
