using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnglishSchool.Modules.Catalogue.Infrastructure;

/// <summary>
/// Catalogue's data, in the <c>catalogue</c> schema. Course content is staff-authored and not account data, so
/// there are no account filters here; learner access is decided by Enrolment.
/// </summary>
public sealed class CatalogueModuleDbContext(DbContextOptions<CatalogueModuleDbContext> options) : DbContext(options)
{
    public const string Schema = "catalogue";

    public DbSet<Track> Tracks => Set<Track>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();

    public DbSet<CourseModule> Modules => Set<CourseModule>();

    public DbSet<LessonItem> LessonItems => Set<LessonItem>();

    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogueModuleDbContext).Assembly);
        modelBuilder.AddOutbox();
        modelBuilder.AddAuditLog();
    }
}

/// <summary>EF Core options shared by the running app and the design-time factory.</summary>
internal static class CatalogueDbOptions
{
    public static DbContextOptionsBuilder UseCatalogueDatabase(this DbContextOptionsBuilder builder, string connectionString) =>
        builder
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", CatalogueModuleDbContext.Schema))
            .UseSnakeCaseNamingConvention();
}

/// <summary>Lets <c>dotnet ef</c> build the context without the app (migrations only; never connects).</summary>
internal sealed class CatalogueDesignTimeFactory : IDesignTimeDbContextFactory<CatalogueModuleDbContext>
{
    public CatalogueModuleDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<CatalogueModuleDbContext>();
        builder.UseCatalogueDatabase("Host=localhost;Database=englishschool_design_time");
        return new CatalogueModuleDbContext(builder.Options);
    }
}
