using System.Text.Json;
using System.Text.Json.Serialization;
using EnglishSchool.Modules.Catalogue.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishSchool.Modules.Catalogue.Infrastructure;

internal sealed class TrackConfiguration : IEntityTypeConfiguration<Track>
{
    // Fixed IDs: seed data must be identical on every build so migrations stay stable.
    internal static readonly Track[] Seeded =
    [
        new(new Guid("0193b000-0000-7000-8000-000000000001"), "kids", 1),
        new(new Guid("0193b000-0000-7000-8000-000000000002"), "teens", 2),
        new(new Guid("0193b000-0000-7000-8000-000000000003"), "adults", 3),
    ];

    public void Configure(EntityTypeBuilder<Track> b)
    {
        b.ToTable("tracks");
        b.HasKey(t => t.Id);
        b.Property(t => t.Id).ValueGeneratedNever();
        b.Property(t => t.Code).HasMaxLength(50);
        b.HasIndex(t => t.Code).IsUnique();
        b.HasData(Seeded);
    }
}

internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b)
    {
        b.ToTable("courses");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Level).HasConversion<string>().HasMaxLength(2);
        b.Property(c => c.Slug).HasMaxLength(Course.SlugMaxLength);
        b.Property(c => c.Title).HasMaxLength(Course.TitleMaxLength);
        b.Property(c => c.Summary).HasMaxLength(Course.SummaryMaxLength);
        b.HasIndex(c => c.Slug).IsUnique();
        b.Property(c => c.RowVersion).IsRowVersion(); // maps to PostgreSQL's xmin system column
        b.HasOne<Track>().WithMany().HasForeignKey(c => c.TrackId).OnDelete(DeleteBehavior.Restrict);
        b.Ignore(c => c.DomainEvents);
    }
}

internal sealed class CourseVersionConfiguration : IEntityTypeConfiguration<CourseVersion>
{
    public void Configure(EntityTypeBuilder<CourseVersion> b)
    {
        b.ToTable("course_versions");
        b.HasKey(v => v.Id);
        b.Property(v => v.Id).ValueGeneratedNever();
        b.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(v => v.ReviewComment).HasMaxLength(CourseVersion.ReviewCommentMaxLength);
        b.Property(v => v.RowVersion).IsRowVersion(); // maps to PostgreSQL's xmin system column
        b.HasIndex(v => new { v.CourseId, v.Number }).IsUnique();

        // At most one version being worked on (Draft or InReview) per course.
        b.HasIndex(v => v.CourseId)
            .HasDatabaseName("ix_course_versions_one_open")
            .IsUnique()
            .HasFilter("status IN ('Draft', 'InReview')");

        b.HasOne<Course>().WithMany().HasForeignKey(v => v.CourseId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(v => v.Modules).WithOne().HasForeignKey(m => m.CourseVersionId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(v => v.Modules).UsePropertyAccessMode(PropertyAccessMode.Field).HasField("_modules");
        b.Ignore(v => v.IsEditable);
        b.Ignore(v => v.DomainEvents);
    }
}

internal sealed class CourseModuleConfiguration : IEntityTypeConfiguration<CourseModule>
{
    public void Configure(EntityTypeBuilder<CourseModule> b)
    {
        b.ToTable("modules");
        b.HasKey(m => m.Id);
        b.Property(m => m.Id).ValueGeneratedNever();
        b.Property(m => m.Title).HasMaxLength(CourseModule.TitleMaxLength);
        b.HasIndex(m => new { m.CourseVersionId, m.SortOrder });
        b.HasMany(m => m.Items).WithOne().HasForeignKey(i => i.ModuleId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(m => m.Items).UsePropertyAccessMode(PropertyAccessMode.Field).HasField("_items");
    }
}

internal sealed class LessonItemConfiguration : IEntityTypeConfiguration<LessonItem>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public void Configure(EntityTypeBuilder<LessonItem> b)
    {
        b.ToTable("lesson_items");
        b.HasKey(i => i.Id);
        b.Property(i => i.Id).ValueGeneratedNever();
        b.Property(i => i.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(i => i.Title).HasMaxLength(LessonItem.TitleMaxLength);
        b.Property(i => i.BodyMarkdown).HasMaxLength(LessonItem.BodyMaxLength);
        b.Property(i => i.UnlockRule)
            .HasColumnType("jsonb")
            .HasConversion(
                rule => JsonSerializer.Serialize(new UnlockRuleJson(rule.Kind, rule.Days), Json),
                json => FromJson(json));
        b.HasIndex(i => new { i.ModuleId, i.SortOrder });
        b.HasIndex(i => i.MediaId).HasFilter("media_id IS NOT NULL");
    }

    private static UnlockRule FromJson(string json)
    {
        var stored = JsonSerializer.Deserialize<UnlockRuleJson>(json, Json)
            ?? throw new InvalidOperationException("Empty unlock rule.");
        var rule = UnlockRule.Create(stored.Kind, stored.Days);
        return rule.IsSuccess ? rule.Value : throw new InvalidOperationException($"Stored unlock rule is invalid: {json}");
    }

    private sealed record UnlockRuleJson(UnlockKind Kind, int? Days);
}
