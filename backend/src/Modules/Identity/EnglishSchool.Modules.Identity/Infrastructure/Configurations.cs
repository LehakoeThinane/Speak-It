using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>Short table names for the ASP.NET Core Identity tables, plus the extra user columns and seeded roles.</summary>
internal static class IdentityTables
{
    // Fixed IDs and stamps: seed data must be identical on every build so migrations stay stable.
    internal static readonly (Guid Id, string Name)[] SeededRoles =
    [
        (new Guid("0193a000-0000-7000-8000-000000000001"), Roles.AccountHolder),
        (new Guid("0193a000-0000-7000-8000-000000000002"), Roles.Learner),
        (new Guid("0193a000-0000-7000-8000-000000000003"), Roles.Tutor),
        (new Guid("0193a000-0000-7000-8000-000000000004"), Roles.Admin),
    ];

    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(b =>
        {
            b.ToTable("users");
            b.Property(u => u.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(u => u.CreatedAt);
            // Children have no email; keep emails unique where present.
            b.HasIndex(u => u.NormalizedEmail).HasDatabaseName("ix_users_normalized_email").IsUnique()
                .HasFilter("normalized_email IS NOT NULL");
        });

        builder.Entity<IdentityRole<Guid>>(b =>
        {
            b.ToTable("roles");
            b.HasData(SeededRoles.Select(r => new IdentityRole<Guid>
            {
                Id = r.Id,
                Name = r.Name,
                NormalizedName = r.Name.ToUpperInvariant(),
                ConcurrencyStamp = r.Id.ToString(),
            }));
        });

        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
    }
}

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> b)
    {
        b.ToTable("accounts");
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.CountryCode).HasMaxLength(2).IsFixedLength();
        b.Property(a => a.PreferredLanguage).HasMaxLength(35);
        b.Ignore(a => a.DomainEvents);

        b.HasIndex(a => a.HolderUserId).IsUnique();
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.HolderUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CountryRule>().WithMany().HasForeignKey(a => a.CountryCode).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(a => a.Learners).WithOne().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(a => a.Learners).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(a => a.Consents).WithOne().HasForeignKey(c => c.AccountId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(a => a.Consents).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class LearnerConfiguration : IEntityTypeConfiguration<Learner>
{
    public void Configure(EntityTypeBuilder<Learner> b)
    {
        b.ToTable("learners");
        b.HasKey(l => l.Id);
        b.Property(l => l.Id).ValueGeneratedNever();
        b.Property(l => l.DisplayName).HasMaxLength(50);
        b.Property(l => l.SignInType).HasConversion<string>().HasMaxLength(20);

        b.HasIndex(l => l.UserId).IsUnique();
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ConsentRecordConfiguration : IEntityTypeConfiguration<ConsentRecord>
{
    public void Configure(EntityTypeBuilder<ConsentRecord> b)
    {
        b.ToTable("consent_records");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.ConsentType).HasConversion<string>().HasMaxLength(40);
        b.Property(c => c.PolicyVersion).HasMaxLength(20);
        b.Property(c => c.IpAddress).HasColumnType("inet");

        b.HasIndex(c => c.LearnerId);
        b.HasOne<Learner>().WithMany().HasForeignKey(c => c.LearnerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.GivenByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CountryRuleConfiguration : IEntityTypeConfiguration<CountryRule>
{
    public void Configure(EntityTypeBuilder<CountryRule> b)
    {
        b.ToTable("country_rules");
        b.HasKey(c => c.CountryCode);
        b.Property(c => c.CountryCode).HasMaxLength(2).IsFixedLength();
        b.Property(c => c.AdultAge).HasDefaultValue(CountryRule.DefaultAdultAge);
        b.Property(c => c.IsBlocked).HasDefaultValue(false);
        b.HasData(CountryCodes.All.Select(code => new CountryRule(code)));
    }
}
