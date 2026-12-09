using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;

namespace EnglishSchool.IntegrationTests.Enrolment;

/// <summary>
/// What learners see: the published catalogue (signed-in users only, never drafts), and an enrolled course's outline
/// and lessons, which only the account and the learner can open, and only when unlocked.
/// </summary>
public sealed class LearnerCourseTests(ApiFactory factory) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_catalogue_lists_published_courses_only_and_needs_sign_in()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var (published, _) = await TestCatalogue.PublishedCourseAsync(admin, "Published English", withLockedItem: true);
        var (draft, _) = await TestCatalogue.DraftCourseAsync(admin, "Draft English");
        var (guardian, _) = await SignedInGuardianAsync();

        var list = await guardian.Http.GetFromJsonAsync<JsonElement>("/api/v1/courses", Ct);
        var course = list.EnumerateArray().ShouldHaveSingleItem();
        course.GetProperty("id").GetGuid().ShouldBe(published);
        course.GetProperty("itemCount").GetInt32().ShouldBe(2);
        course.GetProperty("totalMinutes").GetInt32().ShouldBe(15);

        var detail = await guardian.Http.GetFromJsonAsync<JsonElement>($"/api/v1/courses/{published}", Ct);
        var item = detail.GetProperty("modules")[0].GetProperty("items")[0];
        item.GetProperty("title").GetString().ShouldBe("Hello");
        item.TryGetProperty("bodyHtml", out _).ShouldBeFalse(); // content only through Enrolment

        (await guardian.Http.GetAsync($"/api/v1/courses/{draft}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await factory.CreateClient().GetAsync("/api/v1/courses", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_enrolled_learner_sees_the_outline_and_opens_only_unlocked_lessons()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var (courseId, _) = await TestCatalogue.PublishedCourseAsync(admin, "Lesson English", withLockedItem: true);
        var (guardian, email) = await SignedInGuardianAsync();
        var username = await TestUsers.ChildOfAsync(factory, email);
        var childId = await LearnerIdAsync(guardian, username);
        var enrolmentId = await StartTrialAsync(guardian, childId, courseId);

        var child = new ApiClient(factory.CreateClient());
        (await child.PostAsync("/api/v1/auth/sign-in/child", new { username, pin = "482915" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var outline = await child.Http.GetFromJsonAsync<JsonElement>($"/api/v1/enrolments/{enrolmentId}/outline", Ct);
        outline.GetProperty("enrolment").GetProperty("courseTitle").GetString().ShouldBe("Lesson English");
        var items = outline.GetProperty("modules")[0].GetProperty("items").EnumerateArray().ToList();
        items[0].GetProperty("access").GetString().ShouldBe("Open");
        items[1].GetProperty("access").GetString().ShouldBe("Locked");
        items[1].GetProperty("lockReason").GetString().ShouldBe("NotYet");
        items[1].GetProperty("opensAt").ValueKind.ShouldBe(JsonValueKind.String);
        items[1].GetProperty("dueAt").ValueKind.ShouldBe(JsonValueKind.String);

        var open = await child.Http.GetFromJsonAsync<JsonElement>(Item(enrolmentId, items[0]), Ct);
        open.GetProperty("bodyHtml").GetString()!.ShouldContain("Some text");

        var locked = await child.Http.GetAsync(Item(enrolmentId, items[1]), Ct);
        locked.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ApiClient.ProblemAsync(locked)).GetProperty("code").GetString().ShouldBe("enrolment.item_locked");

        // The guardian can look at their child's course too.
        (await guardian.Http.GetAsync(Item(enrolmentId, items[0]), Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Another_account_and_a_sibling_cannot_see_an_enrolment()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var (courseId, _) = await TestCatalogue.PublishedCourseAsync(admin);
        var (guardian, email) = await SignedInGuardianAsync();
        var first = await TestUsers.ChildOfAsync(factory, email);
        var sibling = await TestUsers.ChildOfAsync(factory, email, pin: "730195");
        var enrolmentId = await StartTrialAsync(guardian, await LearnerIdAsync(guardian, first), courseId);
        var outline = await guardian.Http.GetFromJsonAsync<JsonElement>($"/api/v1/enrolments/{enrolmentId}/outline", Ct);
        var item = outline.GetProperty("modules")[0].GetProperty("items")[0];

        var (stranger, _) = await SignedInGuardianAsync();
        var siblingClient = new ApiClient(factory.CreateClient());
        (await siblingClient.PostAsync("/api/v1/auth/sign-in/child", new { username = sibling, pin = "730195" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        foreach (var client in new[] { stranger, siblingClient })
        {
            (await client.Http.GetAsync($"/api/v1/enrolments/{enrolmentId}/outline", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await client.Http.GetAsync(Item(enrolmentId, item), Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        (await guardian.Http.GetAsync($"/api/v1/enrolments/{enrolmentId}/items/{Guid.CreateVersion7()}", Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static string Item(Guid enrolmentId, JsonElement item) =>
        $"/api/v1/enrolments/{enrolmentId}/items/{item.GetProperty("id").GetGuid()}";

    private static async Task<Guid> StartTrialAsync(ApiClient guardian, Guid learnerId, Guid courseId)
    {
        var response = await guardian.PostAsync("/api/v1/enrolments/trials", new { learnerId, courseId });
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task<(ApiClient Client, string Email)> SignedInGuardianAsync()
    {
        var api = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedGuardianAsync(factory, api);
        (await api.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        api.ForgetAntiforgeryToken();
        return (api, email);
    }

    private static async Task<Guid> LearnerIdAsync(ApiClient guardian, string username)
    {
        var me = await guardian.Http.GetFromJsonAsync<JsonElement>("/api/v1/me", Ct);
        return me.GetProperty("learners").EnumerateArray()
            .Single(l => l.GetProperty("username").GetString() == username).GetProperty("id").GetGuid();
    }
}
