using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.IntegrationTests.Identity;

/// <summary>Adding children, reading learners, resetting PINs, and account isolation through the API.</summary>
public sealed class LearnerTests(ApiFactory factory) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Guardian_adds_a_child_who_can_then_sign_in_and_is_listed_in_me()
    {
        var guardian = await SignedInGuardianAsync();

        var response = await guardian.PostAsync("/api/v1/learners", new { displayName = "Lerato", birthYear = 2016, username = "Lerato.M", pin = "482915" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/learners/{id}");

        var learner = await GetJsonAsync(guardian, $"/api/v1/learners/{id}");
        learner.GetProperty("displayName").GetString().ShouldBe("Lerato");
        learner.GetProperty("username").GetString().ShouldBe("lerato.m"); // lower-cased
        learner.GetProperty("isMinor").GetBoolean().ShouldBeTrue();
        learner.GetProperty("signInType").GetString().ShouldBe("ChildPin");

        (await GetJsonAsync(guardian, "/api/v1/me")).GetProperty("learners").GetArrayLength().ShouldBe(1);

        var child = new ApiClient(factory.CreateClient());
        (await child.PostAsync("/api/v1/auth/sign-in/child", new { username = "lerato.m", pin = "482915" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Adding_a_child_records_the_guardians_consent()
    {
        var guardian = await SignedInGuardianAsync();

        var response = await guardian.PostAsync("/api/v1/learners", new { displayName = "Sipho", birthYear = 2018, username = "sipho1", pin = "739164" });
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        var consent = await db.ConsentRecords.IgnoreQueryFilters().SingleAsync(c => c.LearnerId == id, Ct);
        consent.ConsentType.ToString().ShouldBe("GuardianConsentForChild");
        consent.PolicyVersion.ShouldBe(TestUsers.Policy);
    }

    [Fact]
    public async Task Taken_username_is_409_and_nothing_is_created()
    {
        var guardian = await SignedInGuardianAsync();
        await guardian.PostAsync("/api/v1/learners", new { displayName = "A", birthYear = 2016, username = "samename", pin = "482915" });

        var second = await guardian.PostAsync("/api/v1/learners", new { displayName = "B", birthYear = 2017, username = "SameName", pin = "739164" });

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ApiClient.ProblemAsync(second)).GetProperty("code").GetString().ShouldBe("identity.username_taken");
        (await GetJsonAsync(guardian, "/api/v1/me")).GetProperty("learners").GetArrayLength().ShouldBe(1);
    }

    [Theory]
    [InlineData("123456", "identity.pin_too_simple")]
    [InlineData("111111", "identity.pin_too_simple")]
    [InlineData("12345", "identity.pin_must_be_six_digits")]
    [InlineData("12a456", "identity.pin_must_be_six_digits")]
    public async Task Bad_pins_are_rejected_and_nothing_is_created(string pin, string code)
    {
        var guardian = await SignedInGuardianAsync();

        var response = await guardian.PostAsync("/api/v1/learners", new { displayName = "Kid", birthYear = 2016, username = "kidpin", pin });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(response)).GetProperty("errors").GetProperty("pin")[0].GetString().ShouldBe(code);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        (await db.Users.AnyAsync(u => u.UserName == "kidpin", Ct)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("ab", "identity.username_length")]
    [InlineData("has space", "identity.username_invalid")]
    [InlineData("kid@home", "identity.username_invalid")]
    public async Task Bad_usernames_are_rejected(string username, string code)
    {
        var guardian = await SignedInGuardianAsync();

        var response = await guardian.PostAsync("/api/v1/learners", new { displayName = "Kid", birthYear = 2016, username, pin = "482915" });

        (await ApiClient.ProblemAsync(response)).GetProperty("errors").GetProperty("username")[0].GetString().ShouldBe(code);
    }

    [Fact]
    public async Task A_certain_adult_cannot_be_added_as_a_child()
    {
        var guardian = await SignedInGuardianAsync();

        var response = await guardian.PostAsync("/api/v1/learners", new { displayName = "Grown", birthYear = 2000, username = "grownup", pin = "482915" });

        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.child_is_adult");
    }

    [Fact]
    public async Task Adult_accounts_cannot_add_children()
    {
        var api = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedAdultAsync(factory, api);
        await SignInAsync(api, email);

        var response = await api.PostAsync("/api/v1/learners", new { displayName = "Kid", birthYear = 2016, username = "adultskid", pin = "482915" });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.not_guardian");
    }

    [Fact]
    public async Task Children_and_anonymous_callers_cannot_use_learner_endpoints()
    {
        var guardian = await SignedInGuardianAsync();
        var id = await AddChildAsync(guardian, "kidone", "482915");
        var child = new ApiClient(factory.CreateClient());
        await child.PostAsync("/api/v1/auth/sign-in/child", new { username = "kidone", pin = "482915" });
        child.ForgetAntiforgeryToken();

        (await child.Http.GetAsync(new Uri($"/api/v1/learners/{id}", UriKind.Relative), Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await child.PostAsync("/api/v1/learners", new { displayName = "X", birthYear = 2016, username = "sneaky", pin = "482915" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var anonymous = factory.CreateClient();
        (await anonymous.GetAsync(new Uri($"/api/v1/learners/{id}", UriKind.Relative), Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_guardian_cannot_read_or_change_another_guardians_learners()
    {
        var alice = await SignedInGuardianAsync();
        var aliceChild = await AddChildAsync(alice, "alicekid", "482915");
        var bob = await SignedInGuardianAsync();
        var bobChild = await AddChildAsync(bob, "bobkid", "739164");

        // Read: another account's learner looks exactly like one that doesn't exist.
        var read = await bob.Http.GetAsync(new Uri($"/api/v1/learners/{aliceChild}", UriKind.Relative), Ct);
        var missing = await bob.Http.GetAsync(new Uri($"/api/v1/learners/{Guid.CreateVersion7()}", UriKind.Relative), Ct);
        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ApiClient.ProblemAsync(read)).GetProperty("code").GetString()
            .ShouldBe((await ApiClient.ProblemAsync(missing)).GetProperty("code").GetString());

        // Change: Bob cannot reset Alice's child's PIN, and Alice's child still signs in with the old PIN.
        var change = await bob.PutAsync($"/api/v1/learners/{aliceChild}/pin", new { pin = "246813" });
        change.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await new ApiClient(factory.CreateClient()).PostAsync("/api/v1/auth/sign-in/child", new { username = "alicekid", pin = "482915" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Listing: each guardian sees only their own child.
        var aliceMe = await GetJsonAsync(alice, "/api/v1/me");
        aliceMe.GetProperty("learners").EnumerateArray().Select(l => l.GetProperty("id").GetGuid()).ShouldBe([aliceChild]);
        var bobMe = await GetJsonAsync(bob, "/api/v1/me");
        bobMe.GetProperty("learners").EnumerateArray().Select(l => l.GetProperty("id").GetGuid()).ShouldBe([bobChild]);
    }

    [Fact]
    public async Task Guardian_resets_a_childs_pin_which_also_clears_a_lockout()
    {
        var guardian = await SignedInGuardianAsync();
        var id = await AddChildAsync(guardian, "forgetful", "482915");
        var child = new ApiClient(factory.CreateClient());
        for (var i = 0; i < 5; i++)
        {
            await child.PostAsync("/api/v1/auth/sign-in/child", new { username = "forgetful", pin = "000001" });
        }

        var reset = await guardian.PutAsync($"/api/v1/learners/{id}/pin", new { pin = "246813" });

        reset.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await child.PostAsync("/api/v1/auth/sign-in/child", new { username = "forgetful", pin = "482915" }))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await child.PostAsync("/api/v1/auth/sign-in/child", new { username = "forgetful", pin = "246813" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Pin_reset_rejects_trivial_pins_and_adult_learners()
    {
        var guardian = await SignedInGuardianAsync();
        var id = await AddChildAsync(guardian, "kidtwo", "482915");

        var trivial = await guardian.PutAsync($"/api/v1/learners/{id}/pin", new { pin = "987654" });
        (await ApiClient.ProblemAsync(trivial)).GetProperty("errors").GetProperty("pin")[0].GetString().ShouldBe("identity.pin_too_simple");

        var adult = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedAdultAsync(factory, adult);
        await SignInAsync(adult, email);
        var self = (await GetJsonAsync(adult, "/api/v1/me")).GetProperty("learners")[0].GetProperty("id").GetGuid();
        (await adult.PutAsync($"/api/v1/learners/{self}/pin", new { pin = "246813" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Development_seed_creates_the_documented_logins_once()
    {
        using var seeded = factory.WithWebHostBuilder(b => b.UseSetting("Database:SeedDevelopmentData", "true"));
        var api = new ApiClient(seeded.CreateClient());

        foreach (var email in new[] { DevelopmentSeeder.AdminEmail, DevelopmentSeeder.TutorEmail, DevelopmentSeeder.AdultEmail, DevelopmentSeeder.GuardianEmail })
        {
            var client = new ApiClient(seeded.CreateClient());
            (await client.PostAsync("/api/v1/auth/sign-in", new { email, password = DevelopmentSeeder.Password, rememberMe = false }))
                .StatusCode.ShouldBe(HttpStatusCode.NoContent, email);
        }

        foreach (var (username, _, _, pin) in DevelopmentSeeder.Children)
        {
            (await new ApiClient(seeded.CreateClient()).PostAsync("/api/v1/auth/sign-in/child", new { username, pin }))
                .StatusCode.ShouldBe(HttpStatusCode.NoContent, username);
        }

        await api.PostAsync("/api/v1/auth/sign-in", new { email = DevelopmentSeeder.GuardianEmail, password = DevelopmentSeeder.Password, rememberMe = false });
        api.ForgetAntiforgeryToken();
        (await GetJsonAsync(api, "/api/v1/me")).GetProperty("learners").GetArrayLength().ShouldBe(2);

        // A second start doesn't seed again.
        using var again = factory.WithWebHostBuilder(b => b.UseSetting("Database:SeedDevelopmentData", "true"));
        _ = again.Services;
        await using var scope = again.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        (await db.Users.CountAsync(u => u.Email == DevelopmentSeeder.AdminEmail, Ct)).ShouldBe(1);
    }

    private async Task<ApiClient> SignedInGuardianAsync()
    {
        var api = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedGuardianAsync(factory, api);
        await SignInAsync(api, email);
        return api;
    }

    private static async Task SignInAsync(ApiClient api, string email)
    {
        (await api.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        api.ForgetAntiforgeryToken(); // tokens are bound to the user
    }

    private static async Task<Guid> AddChildAsync(ApiClient guardian, string username, string pin)
    {
        var response = await guardian.PostAsync("/api/v1/learners", new { displayName = "Child", birthYear = 2016, username, pin });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> GetJsonAsync(ApiClient api, string path)
    {
        var response = await api.Http.GetAsync(new Uri(path, UriKind.Relative), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }
}
