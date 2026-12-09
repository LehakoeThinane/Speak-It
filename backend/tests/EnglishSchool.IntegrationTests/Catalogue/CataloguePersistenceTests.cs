using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EnglishSchool.IntegrationTests.Catalogue;

/// <summary>The Catalogue schema on real PostgreSQL: seed data, aggregate round-trip, concurrency and constraints.</summary>
public sealed class CataloguePersistenceTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Author = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Migration_seeds_the_three_tracks()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = Db(scope);

        var codes = await db.Tracks.OrderBy(t => t.SortOrder).Select(t => t.Code).ToListAsync(Ct);

        codes.ShouldBe(["kids", "teens", "adults"]);
    }

    [Fact]
    public async Task A_version_with_modules_items_and_unlock_rules_round_trips_in_order()
    {
        var (courseId, versionId) = await CreateCourseAsync(v =>
        {
            var week1 = v.AddModule("Greetings", 1, Now).Value;
            var week2 = v.AddModule("Family", 2, Now).Value;
            v.AddItem(week1.Id, LessonItemType.Reading, Reading("Hello") with { BodyMarkdown = "# Hi" }, Now);
            v.AddItem(week1.Id, LessonItemType.Video, Reading("Watch") with
            {
                MediaId = Guid.CreateVersion7(),
                UnlockRule = UnlockRule.AfterPrevious,
            }, Now);
            v.AddItem(week2.Id, LessonItemType.Quiz, Reading("Check") with
            {
                IsGraded = true,
                UnlockRule = UnlockRule.Create(UnlockKind.AfterDays, 7).Value,
            }, Now);
            v.ReorderModules([week2.Id, week1.Id], Now);
        });

        await using var scope = factory.Services.CreateAsyncScope();
        var saved = await LoadAsync(Db(scope), versionId);

        saved.CourseId.ShouldBe(courseId);
        saved.Status.ShouldBe(VersionStatus.Draft);
        saved.Modules.Select(m => m.Title).ShouldBe(["Family", "Greetings"]);
        saved.Modules[1].Items.Select(i => i.Title).ShouldBe(["Hello", "Watch"]);
        saved.Modules[1].Items[1].UnlockRule.ShouldBe(UnlockRule.AfterPrevious);
        var quiz = saved.Modules[0].Items.ShouldHaveSingleItem();
        quiz.UnlockRule.Kind.ShouldBe(UnlockKind.AfterDays);
        quiz.UnlockRule.Days.ShouldBe(7);
        quiz.IsGraded.ShouldBeTrue();
    }

    [Fact]
    public async Task Publishing_saves_rendered_html_and_writes_the_event_to_the_outbox()
    {
        var (_, versionId) = await CreateCourseAsync(v =>
        {
            var module = v.AddModule("Week 1", 1, Now).Value;
            v.AddItem(module.Id, LessonItemType.Reading, Reading("Read") with { BodyMarkdown = "hello" }, Now);
        });

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = Db(scope);
            var version = await LoadAsync(db, versionId);
            version.Submit(Author, Now, new HashSet<Guid>()).IsSuccess.ShouldBeTrue();
            version.Publish(Author, requireSecondReviewer: false, md => $"<p>{md}</p>", Now).IsSuccess.ShouldBeTrue();
            await db.SaveChangesAsync(Ct);
        }

        await using var read = factory.Services.CreateAsyncScope();
        var readDb = Db(read);
        var saved = await LoadAsync(readDb, versionId);
        saved.Status.ShouldBe(VersionStatus.Published);
        saved.Modules[0].Items[0].BodyHtml.ShouldBe("<p>hello</p>");
        var types = await readDb.Set<OutboxMessage>().Select(m => m.Type).ToListAsync(Ct);
        types.ShouldContain(t => t.Contains("CourseVersionPublished", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Two_editors_saving_the_same_version_get_a_concurrency_conflict()
    {
        var (_, versionId) = await CreateCourseAsync(v => v.AddModule("Week 1", 1, Now));

        await using var first = factory.Services.CreateAsyncScope();
        await using var second = factory.Services.CreateAsyncScope();
        var db1 = Db(first);
        var db2 = Db(second);
        var v1 = await LoadAsync(db1, versionId);
        var v2 = await LoadAsync(db2, versionId);

        v1.AddModule("Week 2", 2, Now.AddMinutes(1));
        await db1.SaveChangesAsync(Ct);

        v2.AddModule("Other week 2", 2, Now.AddMinutes(2));
        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task A_course_cannot_have_two_open_versions()
    {
        var (courseId, _) = await CreateCourseAsync(_ => { });

        await using var scope = factory.Services.CreateAsyncScope();
        var db = Db(scope);
        var second = CourseVersion.CreateFirst(courseId, Author, Now);
        typeof(CourseVersion).GetProperty(nameof(CourseVersion.Number))!.SetValue(second, 2);
        db.CourseVersions.Add(second);

        var error = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        error.InnerException.ShouldBeOfType<PostgresException>().ConstraintName.ShouldBe("ix_course_versions_one_open");
    }

    [Fact]
    public async Task Catalogue_audit_log_is_append_only()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = Db(scope);
            db.AuditLog.Add(AuditEntry.Create(Author, "catalogue.test", "course", Guid.CreateVersion7(), null, Now));
            await db.SaveChangesAsync(Ct);
        }

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);
        foreach (var sql in new[] { "UPDATE catalogue.audit_log SET action = 'x'", "DELETE FROM catalogue.audit_log" })
        {
            await using var command = new NpgsqlCommand(sql, connection);
            var error = await Should.ThrowAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Ct));
            error.MessageText.ShouldContain("append-only");
        }
    }

    private static CatalogueModuleDbContext Db(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<CatalogueModuleDbContext>();

    private static Task<CourseVersion> LoadAsync(CatalogueModuleDbContext db, Guid versionId) =>
        db.CourseVersions.Include(v => v.Modules).ThenInclude(m => m.Items).SingleAsync(v => v.Id == versionId, Ct);

    private static LessonItemDetails Reading(string title) =>
        new(title, IsGraded: false, IsFreePreview: false, EstimatedMinutes: 10, DueOffsetDays: null,
            UnlockRule.Always, MediaId: null, BodyMarkdown: null);

    private async Task<(Guid CourseId, Guid VersionId)> CreateCourseAsync(Action<CourseVersion> build)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = Db(scope);
        var track = await db.Tracks.FirstAsync(t => t.Code == "adults", Ct);
        var course = Course.Create(track.Id, CefrLevel.A1, $"course-{Guid.CreateVersion7():N}", "Everyday English", "", Now).Value;
        var version = CourseVersion.CreateFirst(course.Id, Author, Now);
        build(version);
        db.Courses.Add(course);
        db.CourseVersions.Add(version);
        await db.SaveChangesAsync(Ct);
        return (course.Id, version.Id);
    }
}
