using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EnglishSchool.IntegrationTests.Infrastructure;

/// <summary>Staff members the way the product makes them: seeded or invited, password set, two-factor turned on.</summary>
public static class TestStaff
{
    private static readonly string[] TutorRole = ["Tutor"];

    /// <summary>A new admin, signed in with two-factor. Returns the client, email and authenticator key.</summary>
    public static async Task<(ApiClient Client, string Email, string Key)> SignedInAdminAsync(WebApplicationFactory<Program> factory)
    {
        var email = TestUsers.NewEmail();
        var token = await StaffSeeding.SeedAdminAsync(factory.Services, email, CancellationToken.None)
            ?? throw new InvalidOperationException("Seeding failed.");
        var client = new ApiClient(factory.CreateClient());
        (await client.PostAsync("/api/v1/auth/accept-invitation", new { userId = token.UserId, token = token.Token, password = TestUsers.Password }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var key = await SignInAndEnableTwoFactorAsync(client, email);
        return (client, email, key);
    }

    /// <summary>A tutor invited by <paramref name="admin"/>, accepted from the email and signed in with two-factor.</summary>
    public static async Task<ApiClient> SignedInTutorAsync(ApiFactory factory, ApiClient admin)
    {
        var email = TestUsers.NewEmail();
        (await admin.PostAsync("/api/v1/staff", new { email, roles = TutorRole })).StatusCode.ShouldBe(HttpStatusCode.Created);
        var mail = await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("accept-invitation", StringComparison.Ordinal));
        var (userId, token) = TestUsers.ParseLink(mail.TextBody, "accept-invitation");
        var tutor = new ApiClient(factory.CreateClient());
        (await tutor.PostAsync("/api/v1/auth/accept-invitation", new { userId, token, password = TestUsers.Password }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await SignInAndEnableTwoFactorAsync(tutor, email);
        return tutor;
    }

    /// <summary>Signs in a staff member who has no two-factor yet, then turns it on (which upgrades the session).</summary>
    public static async Task<string> SignInAndEnableTwoFactorAsync(ApiClient client, string email)
    {
        var signIn = await client.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await signIn.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("twoFactorRequired").GetBoolean().ShouldBeFalse();
        client.ForgetAntiforgeryToken();

        var status = await client.Http.GetFromJsonAsync<JsonElement>("/api/v1/auth/two-factor");
        var key = status.GetProperty("sharedKey").GetString()!;
        (await client.PostAsync("/api/v1/auth/two-factor/enable", new { code = Totp.Code(key) })).StatusCode.ShouldBe(HttpStatusCode.OK);
        client.ForgetAntiforgeryToken();
        return key;
    }

    /// <summary>Full sign-in for a staff member who already has two-factor.</summary>
    public static async Task SignInWithCodeAsync(ApiClient client, string email, string key)
    {
        var signIn = await client.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false });
        (await signIn.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("twoFactorRequired").GetBoolean().ShouldBeTrue();
        (await client.PostAsync("/api/v1/auth/sign-in/two-factor", new { code = Totp.Code(key), rememberMe = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        client.ForgetAntiforgeryToken();
    }
}
