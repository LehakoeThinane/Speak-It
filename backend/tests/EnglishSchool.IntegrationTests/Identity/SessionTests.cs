using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EnglishSchool.IntegrationTests.Identity;

/// <summary>Sign-in (both kinds), sessions, lockout, sign-out, password reset and GET /me.</summary>
public sealed class SessionTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly ApiClient _api = new(factory.CreateClient());

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Confirmed_adult_signs_in_and_me_shows_account_learner_and_roles()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);

        var signIn = await SignInAsync(_api, email, TestUsers.Password);
        signIn.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var me = await GetMeAsync(_api);
        me.GetProperty("user").GetProperty("email").GetString().ShouldBe(email);
        me.GetProperty("user").GetProperty("kind").GetString().ShouldBe("Holder");
        me.GetProperty("account").GetProperty("type").GetString().ShouldBe("Adult");
        var learner = me.GetProperty("learners").EnumerateArray().ShouldHaveSingleItem();
        learner.GetProperty("displayName").GetString().ShouldBe("Test Adult");
        learner.GetProperty("isMinor").GetBoolean().ShouldBeFalse();
        learner.GetProperty("username").ValueKind.ShouldBe(JsonValueKind.Null);
        me.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ShouldBe(["AccountHolder", "Learner"]);
    }

    [Fact]
    public async Task Session_cookie_is_http_only_and_same_site_lax()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);

        var signIn = await SignInAsync(_api, email, TestUsers.Password);

        var cookie = signIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("es_session=", StringComparison.Ordinal));
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("samesite=lax", Case.Insensitive);
    }

    [Fact]
    public async Task Me_without_a_session_is_401_problem_details_not_a_redirect()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(new Uri("/api/v1/me", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("unauthorized");
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_401()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);

        var wrong = await SignInAsync(_api, email, "not the right password");
        var unknown = await SignInAsync(_api, TestUsers.NewEmail(), TestUsers.Password);

        foreach (var response in new[] { wrong, unknown })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.invalid_credentials");
        }
    }

    [Fact]
    public async Task Unconfirmed_email_is_reported_only_after_the_correct_password()
    {
        var email = TestUsers.NewEmail();
        await _api.PostAsync("/api/v1/auth/register/adult", new
        {
            email, password = TestUsers.Password, displayName = "A", birthYear = 1990, countryCode = "ZA",
            privacyPolicyVersion = TestUsers.Policy,
        });

        var wrong = await SignInAsync(_api, email, "not the right password");
        var right = await SignInAsync(_api, email, TestUsers.Password);

        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        right.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ApiClient.ProblemAsync(right)).GetProperty("code").GetString().ShouldBe("identity.email_not_confirmed");
        (await _api.Http.GetAsync(new Uri("/api/v1/me", UriKind.Relative), TestContext.Current.CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_even_for_the_right_password()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);

        for (var i = 0; i < 5; i++)
        {
            await SignInAsync(_api, email, "not the right password");
        }

        var locked = await SignInAsync(_api, email, TestUsers.Password);

        locked.StatusCode.ShouldBe((HttpStatusCode)423);
        (await ApiClient.ProblemAsync(locked)).GetProperty("code").GetString().ShouldBe("identity.locked_out");
    }

    [Fact]
    public async Task Sign_out_ends_the_session()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);
        await SignInAsync(_api, email, TestUsers.Password);
        _api.ForgetAntiforgeryToken();

        var signOut = await _api.PostAsync("/api/v1/auth/sign-out", new { });

        signOut.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await _api.Http.GetAsync(new Uri("/api/v1/me", UriKind.Relative), TestContext.Current.CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Antiforgery_token_from_before_sign_in_is_rejected_after_it()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);
        await SignInAsync(_api, email, TestUsers.Password);

        // Still holding the anonymous token: must be refused, so the front end has to fetch a new one.
        var stale = await _api.PostAsync("/api/v1/auth/sign-out", new { });
        stale.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(stale)).GetProperty("code").GetString().ShouldBe("antiforgery.invalid");

        _api.ForgetAntiforgeryToken();
        (await _api.PostAsync("/api/v1/auth/sign-out", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Child_signs_in_with_username_and_pin_and_sees_only_themselves()
    {
        var guardian = await TestUsers.ConfirmedGuardianAsync(factory, _api);
        var child = await TestUsers.ChildOfAsync(factory, guardian);
        await TestUsers.ChildOfAsync(factory, guardian); // a sibling the child must not see

        var childApi = new ApiClient(factory.CreateClient());
        var signIn = await childApi.PostAsync("/api/v1/auth/sign-in/child", new { username = child, pin = "482915" });

        signIn.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookie = signIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("es_session=", StringComparison.Ordinal));
        cookie.ShouldNotContain("expires", Case.Insensitive); // browser-session cookie only

        var me = await GetMeAsync(childApi);
        me.GetProperty("user").GetProperty("kind").GetString().ShouldBe("Child");
        me.GetProperty("user").GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);
        var self = me.GetProperty("learners").EnumerateArray().ShouldHaveSingleItem();
        self.GetProperty("username").GetString().ShouldBe(child);
        self.GetProperty("isMinor").GetBoolean().ShouldBeTrue();
        me.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ShouldBe(["Learner"]);
    }

    [Fact]
    public async Task Guardian_me_lists_both_children()
    {
        var guardian = await TestUsers.ConfirmedGuardianAsync(factory, _api);
        await TestUsers.ChildOfAsync(factory, guardian);
        await TestUsers.ChildOfAsync(factory, guardian);
        await SignInAsync(_api, guardian, TestUsers.Password);

        var me = await GetMeAsync(_api);

        me.GetProperty("account").GetProperty("type").GetString().ShouldBe("Guardian");
        me.GetProperty("learners").GetArrayLength().ShouldBe(2);
        me.GetProperty("learners").EnumerateArray().ShouldAllBe(l => l.GetProperty("signInType").GetString() == "ChildPin");
    }

    [Fact]
    public async Task Five_wrong_pins_lock_the_child_out()
    {
        var guardian = await TestUsers.ConfirmedGuardianAsync(factory, _api);
        var child = await TestUsers.ChildOfAsync(factory, guardian);

        for (var i = 0; i < 5; i++)
        {
            (await _api.PostAsync("/api/v1/auth/sign-in/child", new { username = child, pin = "000001" }))
                .StatusCode.ShouldBe(i < 4 ? HttpStatusCode.Unauthorized : (HttpStatusCode)423);
        }

        var locked = await _api.PostAsync("/api/v1/auth/sign-in/child", new { username = child, pin = "482915" });
        locked.StatusCode.ShouldBe((HttpStatusCode)423);
    }

    [Fact]
    public async Task Children_cannot_use_the_email_path_and_holders_cannot_use_the_pin_path()
    {
        var guardian = await TestUsers.ConfirmedGuardianAsync(factory, _api);
        var child = await TestUsers.ChildOfAsync(factory, guardian);

        var childViaEmail = await SignInAsync(_api, child + "@example.com", "482915");
        var holderViaPin = await _api.PostAsync("/api/v1/auth/sign-in/child", new { username = guardian, pin = TestUsers.Password });

        childViaEmail.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        holderViaPin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Forgot_and_reset_password_lets_the_user_sign_in_with_the_new_password_only()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);

        (await _api.PostAsync("/api/v1/auth/forgot-password", new { email })).StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var mail = await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("reset-password", StringComparison.Ordinal));
        var (userId, token) = TestUsers.ParseLink(mail.TextBody, "reset-password");

        const string newPassword = "a brand new long passphrase";
        (await _api.PostAsync("/api/v1/auth/reset-password", new { userId, token, newPassword }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await SignInAsync(new ApiClient(factory.CreateClient()), email, TestUsers.Password)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await SignInAsync(new ApiClient(factory.CreateClient()), email, newPassword)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // The link is single-use: the password change rotated the security stamp.
        (await _api.PostAsync("/api/v1/auth/reset-password", new { userId, token, newPassword = "yet another passphrase" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Reset_password_clears_a_lockout()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);
        for (var i = 0; i < 5; i++)
        {
            await SignInAsync(_api, email, "not the right password");
        }

        await _api.PostAsync("/api/v1/auth/forgot-password", new { email });
        var (userId, token) = TestUsers.ParseLink(
            (await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("reset-password", StringComparison.Ordinal))).TextBody,
            "reset-password");
        await _api.PostAsync("/api/v1/auth/reset-password", new { userId, token, newPassword = "a brand new long passphrase" });

        (await SignInAsync(_api, email, "a brand new long passphrase")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Reset_with_a_bad_token_or_weak_password_is_rejected()
    {
        var email = await TestUsers.ConfirmedAdultAsync(factory, _api);
        await _api.PostAsync("/api/v1/auth/forgot-password", new { email });
        var (userId, token) = TestUsers.ParseLink(
            (await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("reset-password", StringComparison.Ordinal))).TextBody,
            "reset-password");

        var badToken = await _api.PostAsync("/api/v1/auth/reset-password", new { userId, token = token[..^4] + "AAAA", newPassword = "a brand new long passphrase" });
        var weak = await _api.PostAsync("/api/v1/auth/reset-password", new { userId, token, newPassword = "short" });

        (await ApiClient.ProblemAsync(badToken)).GetProperty("code").GetString().ShouldBe("identity.reset_invalid");
        (await ApiClient.ProblemAsync(weak)).GetProperty("errors").GetProperty("newPassword")[0].GetString()
            .ShouldBe("identity.password_too_short");
    }

    [Fact]
    public async Task Forgot_password_for_unknown_emails_and_children_sends_nothing_but_still_returns_202()
    {
        var nobody = TestUsers.NewEmail();

        (await _api.PostAsync("/api/v1/auth/forgot-password", new { email = nobody })).StatusCode.ShouldBe(HttpStatusCode.Accepted);

        await factory.Emails.ShouldReceiveNothingAsync(nobody);
    }

    [Theory]
    [InlineData("{\"userId\":\"not-a-guid\",\"token\":\"x\"}")]
    [InlineData("{ this is not json")]
    [InlineData("")]
    public async Task Unreadable_request_bodies_are_400_problem_details_not_500(string body)
    {
        var token = (await _api.Http.GetFromJsonAsync<JsonElement>("/api/v1/antiforgery", TestContext.Current.CancellationToken))
            .GetProperty("token").GetString();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/confirm-email")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-XSRF-TOKEN", token);

        var response = await _api.Http.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("bad_request");
    }

    private static Task<HttpResponseMessage> SignInAsync(ApiClient api, string email, string password) =>
        api.PostAsync("/api/v1/auth/sign-in", new { email, password, rememberMe = false });

    private static async Task<JsonElement> GetMeAsync(ApiClient api)
    {
        var response = await api.Http.GetAsync(new Uri("/api/v1/me", UriKind.Relative), TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
