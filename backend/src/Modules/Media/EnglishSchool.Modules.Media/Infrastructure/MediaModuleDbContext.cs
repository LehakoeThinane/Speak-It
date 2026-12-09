using EnglishSchool.Modules.Media.Domain;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnglishSchool.Modules.Media.Infrastructure;

/// <summary>Media's data, in the <c>media</c> schema. Staff-owned records; no account data.</summary>
public sealed class MediaModuleDbContext(DbContextOptions<MediaModuleDbContext> options) : DbContext(options)
{
    public const string Schema = "media";

    public DbSet<Video> Videos => Set<Video>();

    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Video>(b =>
        {
            b.ToTable("videos");
            b.HasKey(v => v.Id);
            b.Property(v => v.Id).ValueGeneratedNever();
            b.Property(v => v.Provider).HasMaxLength(20);
            b.Property(v => v.ProviderVideoId).HasMaxLength(100);
            b.Property(v => v.Title).HasMaxLength(Video.TitleMaxLength);
            b.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(v => new { v.Provider, v.ProviderVideoId }).IsUnique();
            b.Ignore(v => v.DomainEvents);
        });

        modelBuilder.Entity<WebhookEvent>(b =>
        {
            b.ToTable("webhook_events");
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Provider).HasMaxLength(20);
            b.Property(e => e.Reference).HasMaxLength(200);
            b.Property(e => e.Payload).HasColumnType("jsonb");
            b.HasIndex(e => new { e.Provider, e.Reference }).IsUnique();
            b.HasIndex(e => e.ReceivedAt).HasFilter("processed_at IS NULL");
        });

        modelBuilder.AddOutbox();
        modelBuilder.AddAuditLog();
    }
}

internal static class MediaDbOptions
{
    public static DbContextOptionsBuilder UseMediaDatabase(this DbContextOptionsBuilder builder, string connectionString) =>
        builder
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", MediaModuleDbContext.Schema))
            .UseSnakeCaseNamingConvention();
}

/// <summary>Lets <c>dotnet ef</c> build the context without the app (migrations only; never connects).</summary>
internal sealed class MediaDesignTimeFactory : IDesignTimeDbContextFactory<MediaModuleDbContext>
{
    public MediaModuleDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<MediaModuleDbContext>();
        builder.UseMediaDatabase("Host=localhost;Database=englishschool_design_time");
        return new MediaModuleDbContext(builder.Options);
    }
}
