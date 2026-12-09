using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.Modules.Media.Domain;
using EnglishSchool.Modules.Media.Infrastructure;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.IntegrationTests.Catalogue;

/// <summary>The authoring API: building a course, review and publish, concurrency, repeats and who may do it.</summary>
public sealed class AuthoringTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Courses = "/api/v1/catalogue/courses";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Admin_builds_submits_and_publishes_a_course()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);

        var v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "Greetings", week = 1 }, await GetVersionAsync(admin, draft));
        var moduleId = v.Modules()[0].GetProperty("id").GetGuid();
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items",
            Item("Reading") with { Type = "Reading", BodyMarkdown = "# Hello\n\n<script>alert(1)</script> **there**" }, v);
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items",
            Item("Video") with { Type = "Video", MediaId = await ReadyVideoAsync(), UnlockRule = new("AfterPrevious", null), BodyMarkdown = null }, v);
        v.GetProperty("problems").EnumerateObject().ShouldBeEmpty();

        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/submit", null, v);
        v.GetProperty("status").GetString().ShouldBe("InReview");
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/publish", null, v);

        v.GetProperty("status").GetString().ShouldBe("Published");
        var html = v.Modules()[0].GetProperty("items")[0].GetProperty("bodyHtml").GetString()!;
        html.ShouldContain("<h1");
        html.ShouldContain("<strong>there</strong>");
        html.ShouldNotContain("<script");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogueModuleDbContext>();
        (await db.Set<OutboxMessage>().CountAsync(m => m.Type.Contains("CourseVersionPublished"), Ct)).ShouldBe(1);
        var actions = await db.AuditLog.Where(a => a.TargetId == draft).Select(a => a.Action).ToListAsync(Ct);
        actions.ShouldBe(["catalogue.module_added", "catalogue.item_added", "catalogue.item_added",
            "catalogue.version_submitted", "catalogue.version_published"], ignoreOrder: true);

        var outline = await scope.ServiceProvider.GetRequiredService<ICatalogueModule>().GetPublishedOutlineAsync(draft, Ct);
        outline.ShouldNotBeNull();
        outline.Modules.ShouldHaveSingleItem().Items.Select(i => (i.Type, i.Position, i.UnlockKind))
            .ShouldBe([("Reading", 0, "Always"), ("Video", 1, "AfterPrevious")]);
    }

    [Fact]
    public async Task A_published_version_cannot_be_edited_and_repeating_a_step_is_refused()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var (versionId, v) = await PublishedCourseAsync(admin);
        var moduleId = v.Modules()[0].GetProperty("id").GetGuid();

        await Problem(admin, HttpMethod.Post, $"{Version(versionId)}/modules", new { title = "More", week = 2 }, v,
            HttpStatusCode.Conflict, "catalogue.version_not_editable");
        await Problem(admin, HttpMethod.Delete, $"{Version(versionId)}/modules/{moduleId}", null, v,
            HttpStatusCode.Conflict, "catalogue.version_not_editable");
        await Problem(admin, HttpMethod.Post, $"{Version(versionId)}/publish", null, v,
            HttpStatusCode.Conflict, "catalogue.version_not_in_review");
        await Problem(admin, HttpMethod.Post, $"{Version(versionId)}/submit", null, v,
            HttpStatusCode.Conflict, "catalogue.version_not_draft");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogueModuleDbContext>();
        (await db.Set<OutboxMessage>().CountAsync(m => m.Type.Contains("CourseVersionPublished"), Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Changes_need_the_current_etag()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var first = await GetVersionAsync(admin, draft);

        var missing = await admin.SendAsync(HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 });
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(missing)).GetProperty("code").GetString().ShouldBe("catalogue.if_match_required");

        var saved = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 }, first);
        saved.GetProperty("rowVersion").GetUInt32().ShouldNotBe(first.GetProperty("rowVersion").GetUInt32());

        // A second admin (or tab) still holding the old ETag can't overwrite the change.
        await Problem(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "B", week = 1 }, first,
            HttpStatusCode.Conflict, "catalogue.version_changed");
        (await GetVersionAsync(admin, draft)).Modules().Count.ShouldBe(1);
    }

    [Fact]
    public async Task The_etag_is_sent_as_a_header_and_accepted_back()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);

        var response = await admin.Http.GetAsync(Version(draft), Ct);
        var etag = response.Headers.ETag!.Tag;
        var rowVersion = uint.Parse(etag.Trim('"'), System.Globalization.CultureInfo.InvariantCulture);

        (await admin.SendAsync(HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 }, rowVersion))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Builder_edits_reorder_move_and_remove()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 }, await GetVersionAsync(admin, draft));
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "B", week = 2 }, v);
        var a = v.Modules()[0].GetProperty("id").GetGuid();
        var b = v.Modules()[1].GetProperty("id").GetGuid();
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{a}/items", Item("one"), v);
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{a}/items", Item("two"), v);
        var one = v.Modules()[0].GetProperty("items")[0].GetProperty("id").GetGuid();
        var two = v.Modules()[0].GetProperty("items")[1].GetProperty("id").GetGuid();

        v = await Ok(admin, HttpMethod.Put, $"{Version(draft)}/modules/order", new { ids = new[] { b, a } }, v);
        v.Modules().Select(m => m.GetProperty("title").GetString()).ShouldBe(["B", "A"]);

        v = await Ok(admin, HttpMethod.Put, $"{Version(draft)}/modules/{a}/items/order", new { ids = new[] { two, one } }, v);
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/items/{two}/move", new { toModuleId = b, index = 0 }, v);
        v = await Ok(admin, HttpMethod.Put, $"{Version(draft)}/items/{one}", Item("one, renamed"), v);
        v = await Ok(admin, HttpMethod.Put, $"{Version(draft)}/modules/{a}", new { title = "A2", week = 3 }, v);

        var reloaded = await GetVersionAsync(admin, draft);
        reloaded.Modules().Select(m => m.GetProperty("title").GetString()).ShouldBe(["B", "A2"]);
        reloaded.Modules()[0].GetProperty("items")[0].GetProperty("id").GetGuid().ShouldBe(two);
        reloaded.Modules()[1].GetProperty("items")[0].GetProperty("title").GetString().ShouldBe("one, renamed");

        v = await Ok(admin, HttpMethod.Delete, $"{Version(draft)}/items/{one}", null, v);
        v = await Ok(admin, HttpMethod.Delete, $"{Version(draft)}/modules/{b}", null, v);
        var final = await GetVersionAsync(admin, draft);
        final.Modules().ShouldHaveSingleItem().GetProperty("items").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Bad_input_gets_field_errors()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 }, await GetVersionAsync(admin, draft));
        var moduleId = v.Modules()[0].GetProperty("id").GetGuid();

        var badItem = await admin.SendAsync(HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items",
            Item("x") with { Type = "Podcast", EstimatedMinutes = 0, UnlockRule = new("AfterDays", null) }, v.RowVersion());
        badItem.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await ApiClient.ProblemAsync(badItem)).GetProperty("errors");
        errors.GetProperty("type")[0].GetString().ShouldBe("catalogue.item_type_invalid");
        errors.GetProperty("estimatedMinutes")[0].GetString().ShouldBe("catalogue.minutes_invalid");
        errors.GetProperty("unlockRule")[0].GetString().ShouldBe("catalogue.unlock_rule_invalid");

        await Problem(admin, HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items",
            Item("graded video") with { Type = "Video", IsGraded = true, BodyMarkdown = null }, v, HttpStatusCode.BadRequest, "catalogue.field_not_for_type");
        await Problem(admin, HttpMethod.Put, $"{Version(draft)}/modules/order", new { ids = new[] { Guid.CreateVersion7() } }, v,
            HttpStatusCode.BadRequest, "catalogue.order_mismatch");
        await Problem(admin, HttpMethod.Delete, $"{Version(draft)}/items/{Guid.CreateVersion7()}", null, v,
            HttpStatusCode.NotFound, "catalogue.item_not_found");
    }

    [Fact]
    public async Task An_incomplete_version_cannot_be_submitted_and_the_problems_point_at_items()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 }, await GetVersionAsync(admin, draft));
        var moduleId = v.Modules()[0].GetProperty("id").GetGuid();
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items", Item("No video yet") with { Type = "Video", BodyMarkdown = null }, v);
        var itemId = v.Modules()[0].GetProperty("items")[0].GetProperty("id").GetGuid();
        v.GetProperty("problems").GetProperty(itemId.ToString())[0].GetString().ShouldBe("catalogue.video_missing");

        var response = await admin.SendAsync(HttpMethod.Post, $"{Version(draft)}/submit", null, v.RowVersion());

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiClient.ProblemAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("catalogue.version_incomplete");
        problem.GetProperty("errors").GetProperty(itemId.ToString())[0].GetString().ShouldBe("catalogue.video_missing");
    }

    [Fact]
    public async Task A_video_that_is_not_ready_blocks_review_until_it_is()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "A", week = 1 }, await GetVersionAsync(admin, draft));
        var moduleId = v.Modules()[0].GetProperty("id").GetGuid();
        var (videoId, video) = await UploadingVideoAsync();
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items",
            Item("Watch") with { Type = "Video", MediaId = videoId, BodyMarkdown = null }, v);
        var itemId = v.Modules()[0].GetProperty("items")[0].GetProperty("id").GetGuid().ToString();
        v.GetProperty("problems").GetProperty(itemId)[0].GetString().ShouldBe("catalogue.video_not_ready");

        await Problem(admin, HttpMethod.Post, $"{Version(draft)}/submit", null, v, HttpStatusCode.BadRequest, "catalogue.version_incomplete");

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>();
            db.Attach(video);
            video.MarkReady(60, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(Ct);
        }

        (await GetVersionAsync(admin, draft)).GetProperty("problems").EnumerateObject().ShouldBeEmpty();
        await Ok(admin, HttpMethod.Post, $"{Version(draft)}/submit", null, v);
    }

    [Fact]
    public async Task Return_sends_it_back_with_a_comment_and_it_can_be_edited_again()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var v = await ReadyAsync(admin, draft);
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/submit", null, v);

        await Problem(admin, HttpMethod.Post, $"{Version(draft)}/return", new { comment = "" }, v,
            HttpStatusCode.BadRequest, "validation.failed");
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/return", new { comment = "Add a video." }, v);

        v.GetProperty("status").GetString().ShouldBe("Draft");
        v.GetProperty("reviewComment").GetString().ShouldBe("Add a video.");
        await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "Week 2", week = 2 }, v);
    }

    [Fact]
    public async Task New_version_copies_the_published_one_and_only_one_can_be_open()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var courseId = (await GetVersionAsync(admin, draft)).GetProperty("courseId").GetGuid();

        await ProblemPost(admin, $"{Courses}/{courseId}/versions", HttpStatusCode.Conflict, "catalogue.open_version_exists");

        var v = await ReadyAsync(admin, draft);
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/submit", null, v);
        await ProblemPost(admin, $"{Courses}/{courseId}/versions", HttpStatusCode.Conflict, "catalogue.open_version_exists");
        await Ok(admin, HttpMethod.Post, $"{Version(draft)}/publish", null, v);

        var created = await admin.PostAsync($"{Courses}/{courseId}/versions", new { });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var second = await created.Content.ReadFromJsonAsync<JsonElement>(Ct);
        second.GetProperty("number").GetInt32().ShouldBe(2);
        second.GetProperty("status").GetString().ShouldBe("Draft");
        second.Modules().ShouldHaveSingleItem().GetProperty("title").GetString().ShouldBe("Week 1");

        await ProblemPost(admin, $"{Courses}/{courseId}/versions", HttpStatusCode.Conflict, "catalogue.open_version_exists");

        var course = await admin.Http.GetFromJsonAsync<JsonElement>($"{Courses}/{courseId}", Ct);
        course.GetProperty("versions").EnumerateArray().Select(x => x.GetProperty("status").GetString())
            .ShouldBe(["Draft", "Published"]);
        var list = await admin.Http.GetFromJsonAsync<JsonElement>(Courses, Ct);
        var row = list.EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == courseId);
        row.GetProperty("openVersion").GetProperty("number").GetInt32().ShouldBe(2);
        row.GetProperty("liveVersion").GetProperty("number").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Course_slugs_are_unique_and_validated()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var track = await TrackAsync(admin);

        (await admin.PostAsync(Courses, NewCourse(track, "everyday-english"))).StatusCode.ShouldBe(HttpStatusCode.Created);

        var taken = await admin.PostAsync(Courses, NewCourse(track, "everyday-english"));
        taken.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ApiClient.ProblemAsync(taken)).GetProperty("code").GetString().ShouldBe("catalogue.slug_taken");

        var bad = await admin.PostAsync(Courses, NewCourse(track, "Everyday English"));
        bad.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(bad)).GetProperty("errors").GetProperty("slug")[0].GetString().ShouldBe("catalogue.slug_invalid");

        var unknownTrack = await admin.PostAsync(Courses, NewCourse(Guid.CreateVersion7(), "another"));
        unknownTrack.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(unknownTrack)).GetProperty("code").GetString().ShouldBe("catalogue.track_unknown");
    }

    [Fact]
    public async Task Course_details_can_be_changed()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var courseId = (await GetVersionAsync(admin, draft)).GetProperty("courseId").GetGuid();
        var track = await TrackAsync(admin, "kids");

        var get = await admin.Http.GetAsync($"{Courses}/{courseId}", Ct);
        var before = await get.Content.ReadFromJsonAsync<JsonElement>(Ct);
        get.Headers.ETag!.Tag.ShouldBe($"\"{before.RowVersion()}\"");
        var details = new { trackId = track, level = "A2", title = "Kids English", summary = "Fun" };

        var response = await admin.SendAsync(HttpMethod.Put, $"{Courses}/{courseId}", details, before.RowVersion());

        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        var course = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        course.GetProperty("level").GetString().ShouldBe("A2");
        course.GetProperty("trackId").GetGuid().ShouldBe(track);
        course.GetProperty("title").GetString().ShouldBe("Kids English");
        course.RowVersion().ShouldNotBe(before.RowVersion());
    }

    [Fact]
    public async Task Course_details_need_the_current_etag()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var draft = await CreateCourseAsync(admin);
        var courseId = (await GetVersionAsync(admin, draft)).GetProperty("courseId").GetGuid();
        var before = await admin.Http.GetFromJsonAsync<JsonElement>($"{Courses}/{courseId}", Ct);
        var details = new { trackId = before.GetProperty("trackId").GetGuid(), level = "B1", title = "First", summary = "" };

        var missing = await admin.SendAsync(HttpMethod.Put, $"{Courses}/{courseId}", details);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(missing)).GetProperty("code").GetString().ShouldBe("catalogue.if_match_required");

        (await admin.SendAsync(HttpMethod.Put, $"{Courses}/{courseId}", details, before.RowVersion()))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        // A second admin still holding the old ETag can't overwrite the first one's change.
        var stale = await admin.SendAsync(HttpMethod.Put, $"{Courses}/{courseId}", details, before.RowVersion());
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ApiClient.ProblemAsync(stale)).GetProperty("code").GetString().ShouldBe("catalogue.course_changed");
    }

    [Fact]
    public async Task Markdown_preview_is_rendered_and_sanitised()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);

        var response = await admin.PostAsync("/api/v1/catalogue/markdown-preview", new
        {
            markdown = "[ok](https://example.com) [bad](javascript:alert(1)) <img src=x onerror=alert(1)>",
        });

        var html = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("html").GetString()!;
        html.ShouldContain("href=\"https://example.com\"");
        html.ShouldContain("rel=\"noopener noreferrer nofollow\"");
        html.ShouldNotContain("javascript:");
        html.ShouldNotContain("<img"); // raw HTML is shown as text, never as an element
        html.ShouldContain("&lt;img");
    }

    [Fact]
    public async Task Tutors_learners_and_anonymous_users_cannot_author()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var tutor = await TestStaff.SignedInTutorAsync(factory, admin);
        var learner = new ApiClient(factory.CreateClient());
        var learnerEmail = await TestUsers.ConfirmedAdultAsync(factory, learner);
        (await learner.PostAsync("/api/v1/auth/sign-in", new { email = learnerEmail, password = TestUsers.Password, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        learner.ForgetAntiforgeryToken();
        var anonymous = new ApiClient(factory.CreateClient());
        var track = await TrackAsync(admin);

        foreach (var (client, status) in new[] { (tutor, HttpStatusCode.Forbidden), (learner, HttpStatusCode.Forbidden), (anonymous, HttpStatusCode.Unauthorized) })
        {
            (await client.Http.GetAsync(Courses, Ct)).StatusCode.ShouldBe(status);
            (await client.PostAsync(Courses, NewCourse(track, $"c{Guid.NewGuid():N}"))).StatusCode.ShouldBe(status);
        }

        (await admin.Http.GetFromJsonAsync<JsonElement>(Courses, Ct)).GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task With_four_eyes_on_the_submitter_cannot_publish_but_another_admin_can()
    {
        using var strict = factory.WithWebHostBuilder(b => b.UseSetting("Catalogue:RequireSecondReviewer", "true"));
        var (author, _, _) = await TestStaff.SignedInAdminAsync(strict);
        var (reviewer, _, _) = await TestStaff.SignedInAdminAsync(strict);
        var draft = await CreateCourseAsync(author);
        var v = await ReadyAsync(author, draft);
        v = await Ok(author, HttpMethod.Post, $"{Version(draft)}/submit", null, v);

        await Problem(author, HttpMethod.Post, $"{Version(draft)}/publish", null, v,
            HttpStatusCode.Forbidden, "catalogue.second_reviewer_required");

        var published = await Ok(reviewer, HttpMethod.Post, $"{Version(draft)}/publish", null, v);
        published.GetProperty("status").GetString().ShouldBe("Published");
    }

    // ---- helpers ----

    private async Task<(Guid Id, Video Video)> UploadingVideoAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>();
        var id = Guid.CreateVersion7();
        var video = Video.Create(id, "local", id.ToString(), "Lesson", Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        db.Videos.Add(video);
        await db.SaveChangesAsync(Ct);
        return (id, video);
    }

    private async Task<Guid> ReadyVideoAsync()
    {
        var (id, video) = await UploadingVideoAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>();
        db.Attach(video);
        video.MarkReady(60, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(Ct);
        return id;
    }

    private sealed record UnlockRuleBody(string Kind, int? Days);

    private sealed record ItemBody(
        string Type, string Title, bool IsGraded, bool IsFreePreview, int EstimatedMinutes, int? DueOffsetDays,
        UnlockRuleBody UnlockRule, Guid? MediaId, string? BodyMarkdown);

    private static ItemBody Item(string title) =>
        new("Reading", title, false, false, 10, null, new UnlockRuleBody("Always", null), null, "Some text");

    private static string Version(Guid versionId) => $"/api/v1/catalogue/versions/{versionId}";

    private static object NewCourse(Guid trackId, string slug) =>
        new { trackId, level = "A1", slug, title = "Everyday English", summary = "For beginners" };

    private static async Task<Guid> TrackAsync(ApiClient admin, string code = "adults")
    {
        var tracks = await admin.Http.GetFromJsonAsync<JsonElement>("/api/v1/catalogue/tracks", Ct);
        return tracks.EnumerateArray().Single(t => t.GetProperty("code").GetString() == code).GetProperty("id").GetGuid();
    }

    /// <summary>Creates a course and returns its first draft's ID.</summary>
    private static async Task<Guid> CreateCourseAsync(ApiClient admin)
    {
        var response = await admin.PostAsync(Courses, NewCourse(await TrackAsync(admin), $"course-{Guid.NewGuid():N}"));
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("draftVersionId").GetGuid();
    }

    private static Task<JsonElement> GetVersionAsync(ApiClient admin, Guid versionId) =>
        admin.Http.GetFromJsonAsync<JsonElement>(Version(versionId), Ct);

    /// <summary>Adds one module with one reading, so the draft passes the submit checks.</summary>
    private static async Task<JsonElement> ReadyAsync(ApiClient admin, Guid draft)
    {
        var v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules", new { title = "Week 1", week = 1 }, await GetVersionAsync(admin, draft));
        var moduleId = v.Modules()[0].GetProperty("id").GetGuid();
        return await Ok(admin, HttpMethod.Post, $"{Version(draft)}/modules/{moduleId}/items", Item("Read"), v);
    }

    private static async Task<(Guid VersionId, JsonElement Version)> PublishedCourseAsync(ApiClient admin)
    {
        var draft = await CreateCourseAsync(admin);
        var v = await ReadyAsync(admin, draft);
        v = await Ok(admin, HttpMethod.Post, $"{Version(draft)}/submit", null, v);
        return (draft, await Ok(admin, HttpMethod.Post, $"{Version(draft)}/publish", null, v));
    }

    /// <summary>Sends a change with the ETag of <paramref name="current"/>; expects 200 and returns the new version.</summary>
    private static async Task<JsonElement> Ok(ApiClient client, HttpMethod method, string path, object? body, JsonElement current)
    {
        var response = await client.SendAsync(method, path, body, current.RowVersion());
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private static async Task Problem(
        ApiClient client, HttpMethod method, string path, object? body, JsonElement current, HttpStatusCode status, string code)
    {
        var response = await client.SendAsync(method, path, body, current.RowVersion());
        response.StatusCode.ShouldBe(status, await response.Content.ReadAsStringAsync(Ct));
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe(code);
    }

    private static async Task ProblemPost(ApiClient client, string path, HttpStatusCode status, string code)
    {
        var response = await client.PostAsync(path, new { });
        response.StatusCode.ShouldBe(status);
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe(code);
    }
}

internal static class VersionJson
{
    public static uint RowVersion(this JsonElement version) => version.GetProperty("rowVersion").GetUInt32();

    public static List<JsonElement> Modules(this JsonElement version) => version.GetProperty("modules").EnumerateArray().ToList();
}
