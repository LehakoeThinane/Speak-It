using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.IntegrationTests.Identity;

/// <summary>Two-factor sign-in for staff: set-up, the second sign-in step, recovery codes, lockout and the staff gate.</summary>
public sealed class TwoFactorTests(ApiFactory factory) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Staff_without_two_factor_can_only_reach_set_up_until_they_turn_it_on()
    {
        var (client, email) = await AcceptedAdminAsync();
        var signIn = await client.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        (await signIn.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("twoFactorRequired").GetBoolean().ShouldBeFalse();
        client.ForgetAntiforgeryToken();

        var me = await client.Http.GetFromJsonAsync<JsonElement>("/api/v1/me", Ct);
        me.GetProperty("user").GetProperty("twoFactorEnabled").GetBoolean().ShouldBeFalse();
        me.GetProperty("user").GetProperty("twoFactorSession").GetBoolean().ShouldBeFalse();
        (await client.Http.GetAsync("/api/v1/staff", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var status = await client.Http.GetFromJsonAsync<JsonElement>("/api/v1/auth/two-factor", Ct);
        status.GetProperty("enabled").GetBoolean().ShouldBeFalse();
        var key = status.GetProperty("sharedKey").GetString()!;
        status.GetProperty("authenticatorUri").GetString()!.ShouldStartWith("otpauth://totp/");
        status.GetProperty("authenticatorUri").GetString()!.ShouldContain("issuer=");

        var wrong = await client.PostAsync("/api/v1/auth/two-factor/enable", new { code = "000000" });
        wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(wrong)).GetProperty("code").GetString().ShouldBe("identity.two_factor_invalid");

        var enabled = await client.PostAsync("/api/v1/auth/two-factor/enable", new { code = Totp.Code(key) });
        enabled.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await enabled.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("recoveryCodes").GetArrayLength().ShouldBe(10);
        client.ForgetAntiforgeryToken();

        (await client.Http.GetAsync("/api/v1/staff", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK); // session upgraded
        (await client.PostAsync("/api/v1/auth/two-factor/enable", new { code = Totp.Code(key) })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        (await db.Set<AuditEntry>().CountAsync(e => e.Action == "staff.two_factor_enabled", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task With_two_factor_on_the_password_alone_does_not_sign_in()
    {
        var (_, email, key) = await TestStaff.SignedInAdminAsync(factory);
        var client = new ApiClient(factory.CreateClient());

        var signIn = await client.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await signIn.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("twoFactorRequired").GetBoolean().ShouldBeTrue();
        signIn.Headers.TryGetValues("Set-Cookie", out var cookies);
        (cookies ?? []).ShouldNotContain(c => c.StartsWith("es_session=", StringComparison.Ordinal));
        (await client.Http.GetAsync("/api/v1/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var wrong = await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = "000000", rememberMe = false });
        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ApiClient.ProblemAsync(wrong)).GetProperty("code").GetString().ShouldBe("identity.two_factor_invalid");

        (await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = Totp.Code(key), rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        client.ForgetAntiforgeryToken();

        var me = await client.Http.GetFromJsonAsync<JsonElement>("/api/v1/me", Ct);
        me.GetProperty("user").GetProperty("twoFactorSession").GetBoolean().ShouldBeTrue();
        (await client.Http.GetAsync("/api/v1/staff", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_second_step_without_the_password_step_fails()
    {
        var client = new ApiClient(factory.CreateClient());

        var response = await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = "123456", rememberMe = false });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Exactly_one_of_code_and_recovery_code_is_needed()
    {
        var client = new ApiClient(factory.CreateClient());

        (await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { rememberMe = false })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = "123456", recoveryCode = "abcd", rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_recovery_code_signs_in_once()
    {
        var (admin, email, _) = await TestStaff.SignedInAdminAsync(factory);
        var renewed = await admin.PostAsync("/api/v1/auth/two-factor/recovery-codes", new { });
        renewed.StatusCode.ShouldBe(HttpStatusCode.OK);
        var code = (await renewed.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("recoveryCodes")[0].GetString()!;

        var first = new ApiClient(factory.CreateClient());
        await first.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        (await first.PostAsync("/api/v1/auth/sign-in/two-factor", new { recoveryCode = code, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var second = new ApiClient(factory.CreateClient());
        await second.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        (await second.PostAsync("/api/v1/auth/sign-in/two-factor", new { recoveryCode = code, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var status = await admin.Http.GetFromJsonAsync<JsonElement>("/api/v1/auth/two-factor", Ct);
        status.GetProperty("recoveryCodesLeft").GetInt32().ShouldBe(9);
    }

    [Fact]
    public async Task Five_wrong_codes_lock_the_account()
    {
        var (_, email, key) = await TestStaff.SignedInAdminAsync(factory);
        var client = new ApiClient(factory.CreateClient());
        await client.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });

        HttpResponseMessage? last = null;
        for (var i = 0; i < 5; i++)
        {
            last = await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = "000000", rememberMe = false });
        }

        last!.StatusCode.ShouldBe(HttpStatusCode.Locked);
        (await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = Totp.Code(key), rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.Locked);
    }

    [Fact]
    public async Task Learners_cannot_use_two_factor_set_up_yet()
    {
        var learner = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedAdultAsync(factory, learner);
        await learner.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        learner.ForgetAntiforgeryToken();

        (await learner.Http.GetAsync("/api/v1/auth/two-factor", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Seeded_development_staff_have_two_factor_with_the_documented_key()
    {
        await using var seeded = factory.WithWebHostBuilder(b => b.UseSetting("Database:SeedDevelopmentData", "true"));
        _ = seeded.Services;
        var client = new ApiClient(seeded.CreateClient());

        var signIn = await client.PostAsync("/api/v1/auth/sign-in", new { email = DevelopmentSeeder.AdminEmail, password = DevelopmentSeeder.Password, rememberMe = false });
        (await signIn.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("twoFactorRequired").GetBoolean().ShouldBeTrue();
        (await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = Totp.Code(DevelopmentSeeder.StaffAuthenticatorKey), rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task<(ApiClient Client, string Email)> AcceptedAdminAsync()
    {
        var email = TestUsers.NewEmail();
        var token = await StaffSeeding.SeedAdminAsync(factory.Services, email, Ct) ?? throw new InvalidOperationException();
        var client = new ApiClient(factory.CreateClient());
        (await client.PostAsync("/api/v1/auth/accept-invitation", new { userId = token.UserId, token = token.Token, password = TestUsers.Password }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return (client, email);
    }
}
