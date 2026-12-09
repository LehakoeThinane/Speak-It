using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Enrolment;
using EnglishSchool.Modules.Enrolment.Contracts;
using EnglishSchool.Modules.Enrolment.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EnglishSchool.IntegrationTests.Enrolment;

/// <summary>
/// Free trials (Stage 3 D1/D2): who may start one, once per holder, refusals and repeats, account isolation, and the
/// timer that sends "ending soon" and ends them.
/// </summary>
public sealed class TrialTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Trials = "/api/v1/enrolments/trials";
    private const string Enrolments = "/api/v1/enrolments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Guardian_starts_a_trial_for_their_child()
    {
        var courseId = await PublishedCourseAsync("Kids English");
        var (guardian, email) = await SignedInGuardianAsync();
        var childId = await AddChildAsync(guardian);

        var response = await guardian.PostAsync(Trials, new { learnerId = childId, courseId });

        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        var trial = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        trial.GetProperty("status").GetString().ShouldBe("Trial");
        trial.GetProperty("hasAccess").GetBoolean().ShouldBeTrue();
        var enrolled = trial.GetProperty("enrolledAt").GetDateTimeOffset();
        (trial.GetProperty("trialEndsAt").GetDateTimeOffset() - enrolled).ShouldBe(TimeSpan.FromDays(14));

        var list = await guardian.Http.GetFromJsonAsync<JsonElement>(Enrolments, Ct);
        list.EnumerateArray().ShouldHaveSingleItem().GetProperty("learnerId").GetGuid().ShouldBe(childId);

        var mail = await factory.Emails.WaitForAsync(email, m => m.Subject.Contains("trial", StringComparison.OrdinalIgnoreCase));
        mail.Subject.ShouldContain("Kids English");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EnrolmentModuleDbContext>();
        (await db.AuditLog.CountAsync(a => a.Action == "enrolment.trial_started", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task An_adult_starts_a_trial_for_themselves()
    {
        var courseId = await PublishedCourseAsync();
        var api = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedAdultAsync(factory, api);
        await SignInAsync(api, email);
        var me = await api.Http.GetFromJsonAsync<JsonElement>("/api/v1/me", Ct);
        var learnerId = me.GetProperty("learners")[0].GetProperty("id").GetGuid();

        (await api.PostAsync(Trials, new { learnerId, courseId })).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Each_holder_gets_one_trial_and_repeats_are_refused()
    {
        var first = await PublishedCourseAsync();
        var second = await PublishedCourseAsync();
        var (guardian, _) = await SignedInGuardianAsync();
        var childA = await AddChildAsync(guardian);
        var childB = await AddChildAsync(guardian);
        (await guardian.PostAsync(Trials, new { learnerId = childA, courseId = first })).StatusCode.ShouldBe(HttpStatusCode.Created);

        await ProblemAsync(guardian, new { learnerId = childA, courseId = first }, HttpStatusCode.Conflict, "enrolment.already_enrolled");
        await ProblemAsync(guardian, new { learnerId = childA, courseId = second }, HttpStatusCode.Conflict, "enrolment.trial_used");
        await ProblemAsync(guardian, new { learnerId = childB, courseId = second }, HttpStatusCode.Conflict, "enrolment.trial_used");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EnrolmentModuleDbContext>();
        (await db.Enrolments.IgnoreQueryFilters().CountAsync(Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Two_trial_requests_at_once_create_one_enrolment()
    {
        var courseId = await PublishedCourseAsync();
        var (guardian, _) = await SignedInGuardianAsync();
        var child = await AddChildAsync(guardian);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => guardian.PostAsync(Trials, new { learnerId = child, courseId })));

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(3);
    }

    [Fact]
    public async Task A_child_cannot_start_a_trial()
    {
        var courseId = await PublishedCourseAsync();
        var (guardian, email) = await SignedInGuardianAsync();
        var username = await TestUsers.ChildOfAsync(factory, email);
        var childId = await LearnerIdAsync(guardian, username);
        var child = new ApiClient(factory.CreateClient());
        (await child.PostAsync("/api/v1/auth/sign-in/child", new { username, pin = "482915" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        child.ForgetAntiforgeryToken();

        await ProblemAsync(child, new { learnerId = childId, courseId }, HttpStatusCode.Forbidden, "enrolment.holder_only");
    }

    [Fact]
    public async Task Another_accounts_learner_is_not_found()
    {
        var courseId = await PublishedCourseAsync();
        var (alice, _) = await SignedInGuardianAsync();
        var (bob, _) = await SignedInGuardianAsync();
        var bobsChild = await AddChildAsync(bob);

        await ProblemAsync(alice, new { learnerId = bobsChild, courseId }, HttpStatusCode.NotFound, "enrolment.learner_not_found");
    }

    [Fact]
    public async Task Unpublished_and_unknown_courses_are_not_available()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var (draftCourse, _) = await TestCatalogue.DraftCourseAsync(admin);
        var (guardian, _) = await SignedInGuardianAsync();
        var child = await AddChildAsync(guardian);

        await ProblemAsync(guardian, new { learnerId = child, courseId = draftCourse }, HttpStatusCode.NotFound, "enrolment.course_not_available");
        await ProblemAsync(guardian, new { learnerId = child, courseId = Guid.CreateVersion7() }, HttpStatusCode.NotFound, "enrolment.course_not_available");
    }

    [Fact]
    public async Task Starting_a_trial_needs_sign_in_and_antiforgery()
    {
        var anonymous = factory.CreateClient();
        (await anonymous.PostAsJsonAsync(Trials, new { learnerId = Guid.NewGuid(), courseId = Guid.NewGuid() }, Ct))
            .StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.BadRequest);

        var (guardian, _) = await SignedInGuardianAsync();
        (await guardian.PostWithoutAntiforgeryAsync(Trials, new { learnerId = Guid.NewGuid(), courseId = Guid.NewGuid() }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Accounts_see_only_their_own_enrolments_and_a_child_sees_only_theirs()
    {
        var courseId = await PublishedCourseAsync();
        var (alice, aliceEmail) = await SignedInGuardianAsync();
        var username = await TestUsers.ChildOfAsync(factory, aliceEmail);
        var childId = await LearnerIdAsync(alice, username);
        await AddChildAsync(alice); // a sibling with no enrolment
        (await alice.PostAsync(Trials, new { learnerId = childId, courseId })).StatusCode.ShouldBe(HttpStatusCode.Created);
        var (bob, _) = await SignedInGuardianAsync();

        (await bob.Http.GetFromJsonAsync<JsonElement>(Enrolments, Ct)).GetArrayLength().ShouldBe(0);

        var child = new ApiClient(factory.CreateClient());
        await child.PostAsync("/api/v1/auth/sign-in/child", new { username, pin = "482915" });
        child.ForgetAntiforgeryToken();
        (await child.Http.GetFromJsonAsync<JsonElement>(Enrolments, Ct)).EnumerateArray().ShouldHaveSingleItem()
            .GetProperty("learnerId").GetGuid().ShouldBe(childId);

        await using var scope = factory.Services.CreateAsyncScope();
        var module = scope.ServiceProvider.GetRequiredService<IEnrolmentModule>();
        (await module.GetEnrolmentsAsync(childId, Ct)).ShouldHaveSingleItem().HasAccess.ShouldBeTrue();
    }

    [Fact]
    public async Task The_timer_sends_ending_soon_once_then_ends_the_trial()
    {
        var courseId = await PublishedCourseAsync("Timer English");
        var (guardian, email) = await SignedInGuardianAsync();
        var child = await AddChildAsync(guardian);
        var started = await (await guardian.PostAsync(Trials, new { learnerId = child, courseId }))
            .Content.ReadFromJsonAsync<JsonElement>(Ct);
        var endsAt = started.GetProperty("trialEndsAt").GetDateTimeOffset();
        var clock = new MutableTimeProvider(endsAt - TimeSpan.FromDays(5));

        (await RunTimerAsync(clock)).ShouldBe(new TrialTimerResult(0, 0));

        clock.Advance(TimeSpan.FromDays(4)); // one day left
        (await RunTimerAsync(clock)).ShouldBe(new TrialTimerResult(1, 0));
        (await RunTimerAsync(clock)).ShouldBe(new TrialTimerResult(0, 0)); // not twice
        await factory.Emails.WaitForAsync(email, m => m.Subject.Contains("ends soon", StringComparison.Ordinal));

        clock.Advance(TimeSpan.FromDays(1));
        (await RunTimerAsync(clock)).ShouldBe(new TrialTimerResult(0, 1));
        (await RunTimerAsync(clock)).ShouldBe(new TrialTimerResult(0, 0));
        await factory.Emails.WaitForAsync(email, m => m.Subject.Contains("has ended", StringComparison.Ordinal));

        var list = await guardian.Http.GetFromJsonAsync<JsonElement>(Enrolments, Ct);
        var ended = list.EnumerateArray().ShouldHaveSingleItem();
        ended.GetProperty("status").GetString().ShouldBe("Ended");
        ended.GetProperty("hasAccess").GetBoolean().ShouldBeFalse();

        // An ended trial frees the course for a paid enrolment later, but not a second trial.
        await ProblemAsync(guardian, new { learnerId = child, courseId }, HttpStatusCode.Conflict, "enrolment.trial_used");
    }

    private async Task<TrialTimerResult> RunTimerAsync(TimeProvider clock)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var timer = new TrialTimer(
            scope.ServiceProvider.GetRequiredService<EnrolmentModuleDbContext>(),
            clock,
            scope.ServiceProvider.GetRequiredService<IOptions<EnrolmentOptions>>(),
            NullLogger<TrialTimer>.Instance);
        return await timer.RunAsync(Ct);
    }

    private async Task<Guid> PublishedCourseAsync(string title = "Everyday English")
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        return (await TestCatalogue.PublishedCourseAsync(admin, title)).CourseId;
    }

    private async Task<(ApiClient Client, string Email)> SignedInGuardianAsync()
    {
        var api = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedGuardianAsync(factory, api);
        await SignInAsync(api, email);
        return (api, email);
    }

    private static async Task SignInAsync(ApiClient api, string email)
    {
        (await api.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        api.ForgetAntiforgeryToken(); // tokens are bound to the user
    }

    private static async Task<Guid> AddChildAsync(ApiClient guardian)
    {
        var response = await guardian.PostAsync("/api/v1/learners",
            new { displayName = "Kid", birthYear = 2016, username = $"kid{Guid.NewGuid():N}"[..16], pin = "482915" });
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> LearnerIdAsync(ApiClient guardian, string username)
    {
        var me = await guardian.Http.GetFromJsonAsync<JsonElement>("/api/v1/me", Ct);
        return me.GetProperty("learners").EnumerateArray()
            .Single(l => l.GetProperty("username").GetString() == username).GetProperty("id").GetGuid();
    }

    private static async Task ProblemAsync(ApiClient client, object body, HttpStatusCode status, string code)
    {
        var response = await client.PostAsync(Trials, body);
        response.StatusCode.ShouldBe(status, await response.Content.ReadAsStringAsync(Ct));
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe(code);
    }
}
