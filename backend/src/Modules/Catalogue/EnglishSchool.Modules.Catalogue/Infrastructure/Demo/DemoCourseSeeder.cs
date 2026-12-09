using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnglishSchool.Modules.Catalogue.Infrastructure.Demo;

/// <summary>
/// Development-only demo courses (<see cref="DemoCourses"/>), published at start-up when
/// <c>Database:SeedDevelopmentData</c> is true, like the demo users. Refuses to run in Production. Each course is
/// built through the domain (create, add modules and items, submit, publish), so it obeys every authoring rule, and is
/// skipped if its slug already exists, so restarts change nothing.
/// </summary>
internal sealed partial class DemoCourseSeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<DemoCourseSeeder> logger) : IHostedService
{
    /// <summary>Recorded as author and reviewer of demo content, so the audit log shows where it came from.</summary>
    public static readonly Guid DemoAuthorId = new("0193b000-0000-7000-8000-00000000de30");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Database:SeedDevelopmentData", defaultValue: false))
        {
            return;
        }

        if (environment.IsProduction())
        {
            throw new InvalidOperationException("Demo courses must never be seeded in Production.");
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogueModuleDbContext>();
        var markdown = scope.ServiceProvider.GetRequiredService<MarkdownRenderer>();
        var tracks = await db.Tracks.AsNoTracking().ToDictionaryAsync(t => t.Code, t => t.Id, cancellationToken);
        var existing = await db.Courses.AsNoTracking().Select(c => c.Slug).ToListAsync(cancellationToken);

        var added = 0;
        foreach (var demo in DemoCourses.All.Where(d => !existing.Contains(d.Slug)))
        {
            Publish(db, markdown, tracks[demo.TrackCode], demo);
            await db.SaveChangesAsync(cancellationToken);
            added++;
        }

        if (added > 0)
        {
            LogSeeded(logger, added);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void Publish(CatalogueModuleDbContext db, MarkdownRenderer markdown, Guid trackId, DemoCourse demo)
    {
        var now = timeProvider.GetUtcNow();
        var course = Must(Course.Create(trackId, demo.Level, demo.Slug, demo.Title, demo.Summary, now));
        var version = CourseVersion.CreateFirst(course.Id, DemoAuthorId, now);

        foreach (var demoModule in demo.Modules)
        {
            var module = Must(version.AddModule(demoModule.Title, demoModule.Week, now));
            foreach (var item in demoModule.Items)
            {
                var unlock = item.OpensAfterDays is { } days ? Must(UnlockRule.Create(UnlockKind.AfterDays, days)) : UnlockRule.Always;
                var graded = LessonItem.CanBeGraded(item.Type);
                Must(version.AddItem(module.Id, item.Type, new LessonItemDetails(
                    item.Title, graded, item.FreePreview, item.Minutes, demoModule.Week * 7, unlock, null, item.Body), now));
            }
        }

        Must(version.Submit(DemoAuthorId, now, new HashSet<Guid>()));
        Must(version.Publish(DemoAuthorId, requireSecondReviewer: false, markdown.Render, now));

        db.Courses.Add(course);
        db.CourseVersions.Add(version);
        db.AuditLog.Add(AuditEntry.Create(DemoAuthorId, "catalogue.demo_course_seeded", "course", course.Id, new { course.Slug }, now));
    }

    private static T Must<T>(Result<T> result) =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException($"Demo course is invalid: {result.Error.Code}");

    private static void Must(Result result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Demo course is invalid: {result.Error.Code}");
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {Count} demo courses")]
    private static partial void LogSeeded(ILogger logger, int count);
}
