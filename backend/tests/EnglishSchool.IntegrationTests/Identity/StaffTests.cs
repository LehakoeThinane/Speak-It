using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EnglishSchool.IntegrationTests.Identity;

/// <summary>Staff invitations, acceptance, the staff list, the audit log, and who may do what.</summary>
public sealed class StaffTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly string[] TutorOnly = ["Tutor"];
    private static readonly string[] AdminOnly = ["Admin"];
    private static readonly string[] AdminAndTutor = ["Admin", "Tutor"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Seeded_admin_accepts_the_invitation_signs_in_and_has_the_admin_role()
    {
        var (admin, email) = await SignedInAdminAsync();

        var me = await admin.Http.GetFromJsonAsync<JsonElement>("/api/v1/me", Ct);
        me.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ShouldContain("Admin");
        me.GetProperty("user").GetProperty("email").GetString().ShouldBe(email);
    }

    [Fact]
    public async Task Admin_invites_a_tutor_who_accepts_from_the_email_and_signs_in()
    {
        var (admin, _) = await SignedInAdminAsync();
        var tutorEmail = TestUsers.NewEmail();

        var invite = await admin.PostAsync("/api/v1/staff", new { email = tutorEmail, roles = TutorOnly });
        invite.StatusCode.ShouldBe(HttpStatusCode.Created);

        var tutor = new ApiClient(factory.CreateClient());
        (await tutor.PostAsync("/api/v1/auth/sign-in", new { email = tutorEmail, password = TestUsers.Password, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized); // no password until they accept

        await AcceptFromEmailAsync(tutor, tutorEmail);
        await SignInAsync(tutor, tutorEmail);

        var staff = await admin.Http.GetFromJsonAsync<JsonElement>("/api/v1/staff", Ct);
        var row = staff.EnumerateArray().Single(s => s.GetProperty("email").GetString() == tutorEmail);
        row.GetProperty("status").GetString().ShouldBe("Active");
        row.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ShouldBe(["Tutor"]);
    }

    [Fact]
    public async Task One_person_can_be_admin_and_tutor()
    {
        var (admin, _) = await SignedInAdminAsync();
        var email = TestUsers.NewEmail();

        (await admin.PostAsync("/api/v1/staff", new { email, roles = AdminAndTutor })).StatusCode.ShouldBe(HttpStatusCode.Created);

        var staff = await admin.Http.GetFromJsonAsync<JsonElement>("/api/v1/staff", Ct);
        staff.EnumerateArray().Single(s => s.GetProperty("email").GetString() == email)
            .GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ShouldBe(["Admin", "Tutor"]);
    }

    [Fact]
    public async Task Inviting_records_who_did_it_in_the_audit_log()
    {
        var (admin, adminEmail) = await SignedInAdminAsync();
        var response = await admin.PostAsync("/api/v1/staff", new { email = TestUsers.NewEmail(), roles = TutorOnly });
        var tutorId = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        var adminId = (await db.Users.SingleAsync(u => u.Email == adminEmail, Ct)).Id;
        var entry = await db.Set<AuditEntry>().SingleAsync(e => e.Action == "staff.invited", Ct);
        entry.ActorUserId.ShouldBe(adminId);
        entry.TargetId.ShouldBe(tutorId);
        entry.Details.ShouldContain("Tutor");
    }

    [Fact]
    public async Task Audit_log_rows_cannot_be_changed_or_deleted()
    {
        await SignedInAdminAsync(); // writes audit entries

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);

        foreach (var sql in new[] { "UPDATE identity.audit_log SET action = 'x'", "DELETE FROM identity.audit_log" })
        {
            await using var command = new NpgsqlCommand(sql, connection);
            var error = await Should.ThrowAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Ct));
            error.MessageText.ShouldContain("append-only");
        }
    }

    [Fact]
    public async Task Inviting_an_email_that_is_already_used_is_a_conflict()
    {
        var (admin, _) = await SignedInAdminAsync();
        var anyone = new ApiClient(factory.CreateClient());
        var holderEmail = await TestUsers.ConfirmedAdultAsync(factory, anyone);

        var response = await admin.PostAsync("/api/v1/staff", new { email = holderEmail, roles = TutorOnly });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.email_in_use");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Learner")]
    [InlineData("Tutor,Tutor")]
    public async Task Invitations_need_valid_staff_roles(string roleList)
    {
        var roles = roleList.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var (admin, _) = await SignedInAdminAsync();

        var response = await admin.PostAsync("/api/v1/staff", new { email = TestUsers.NewEmail(), roles });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Only_admins_may_manage_staff()
    {
        var anonymous = new ApiClient(factory.CreateClient());
        (await anonymous.Http.GetAsync("/api/v1/staff", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var learner = new ApiClient(factory.CreateClient());
        var learnerEmail = await TestUsers.ConfirmedAdultAsync(factory, learner);
        await SignInAsync(learner, learnerEmail);
        (await learner.PostAsync("/api/v1/staff", new { email = TestUsers.NewEmail(), roles = AdminOnly }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var (admin, _) = await SignedInAdminAsync();
        var tutorEmail = TestUsers.NewEmail();
        await admin.PostAsync("/api/v1/staff", new { email = tutorEmail, roles = TutorOnly });
        var tutor = new ApiClient(factory.CreateClient());
        await AcceptFromEmailAsync(tutor, tutorEmail);
        await SignInAsync(tutor, tutorEmail);
        (await tutor.Http.GetAsync("/api/v1/staff", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_invitation_link_works_once_and_bad_tokens_get_the_same_error()
    {
        var (admin, _) = await SignedInAdminAsync();
        var email = TestUsers.NewEmail();
        await admin.PostAsync("/api/v1/staff", new { email, roles = TutorOnly });
        var mail = await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("accept-invitation", StringComparison.Ordinal));
        var (userId, token) = TestUsers.ParseLink(mail.TextBody, "accept-invitation");
        var anyone = new ApiClient(factory.CreateClient());

        var bad = await anyone.PostAsync("/api/v1/auth/accept-invitation", new { userId, token = "not-a-token", password = TestUsers.Password });
        (await ApiClient.ProblemAsync(bad)).GetProperty("code").GetString().ShouldBe("identity.invitation_invalid");

        (await anyone.PostAsync("/api/v1/auth/accept-invitation", new { userId, token, password = TestUsers.Password }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var again = await anyone.PostAsync("/api/v1/auth/accept-invitation", new { userId, token, password = "another long password" });
        again.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(again)).GetProperty("code").GetString().ShouldBe("identity.invitation_invalid");
    }

    [Fact]
    public async Task A_short_password_is_rejected_on_acceptance()
    {
        var (admin, _) = await SignedInAdminAsync();
        var email = TestUsers.NewEmail();
        await admin.PostAsync("/api/v1/staff", new { email, roles = TutorOnly });
        var mail = await factory.Emails.WaitForAsync(email);
        var (userId, token) = TestUsers.ParseLink(mail.TextBody, "accept-invitation");

        var response = await new ApiClient(factory.CreateClient())
            .PostAsync("/api/v1/auth/accept-invitation", new { userId, token, password = "short" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.password_invalid");
    }

    [Fact]
    public async Task Resending_sends_a_new_email_until_the_invitation_is_accepted()
    {
        var (admin, _) = await SignedInAdminAsync();
        var email = TestUsers.NewEmail();
        var invite = await admin.PostAsync("/api/v1/staff", new { email, roles = TutorOnly });
        var id = (await invite.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        await factory.Emails.WaitForAsync(email);

        (await admin.PostAsync($"/api/v1/staff/{id}/invitation", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await WaitUntilAsync(() => factory.Emails.To(email).Count == 2);

        await AcceptFromEmailAsync(new ApiClient(factory.CreateClient()), email);
        (await admin.PostAsync($"/api/v1/staff/{id}/invitation", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostAsync($"/api/v1/staff/{Guid.NewGuid()}/invitation", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Seeding_an_email_that_exists_changes_nothing()
    {
        var email = TestUsers.NewEmail();
        (await StaffSeeding.SeedAdminAsync(factory.Services, email, Ct)).ShouldNotBeNull();
        (await StaffSeeding.SeedAdminAsync(factory.Services, email, Ct)).ShouldBeNull();
    }

    private async Task<(ApiClient Client, string Email)> SignedInAdminAsync()
    {
        var email = TestUsers.NewEmail();
        var token = await StaffSeeding.SeedAdminAsync(factory.Services, email, Ct) ?? throw new InvalidOperationException();
        var client = new ApiClient(factory.CreateClient());
        (await client.PostAsync("/api/v1/auth/accept-invitation", new { userId = token.UserId, token = token.Token, password = TestUsers.Password }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await SignInAsync(client, email);
        return (client, email);
    }

    private async Task AcceptFromEmailAsync(ApiClient client, string email)
    {
        var mail = await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("accept-invitation", StringComparison.Ordinal));
        var (userId, token) = TestUsers.ParseLink(mail.TextBody, "accept-invitation");
        (await client.PostAsync("/api/v1/auth/accept-invitation", new { userId, token, password = TestUsers.Password }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task SignInAsync(ApiClient client, string email)
    {
        (await client.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        client.ForgetAntiforgeryToken();
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
        }

        condition().ShouldBeTrue();
    }
}
