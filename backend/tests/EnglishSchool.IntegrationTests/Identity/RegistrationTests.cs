using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.IntegrationTests.Identity;

/// <summary>Adult and guardian registration, email confirmation and resend, end to end through the outbox.</summary>
public sealed partial class RegistrationTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Policy = "2026-12";
    private const string GoodPassword = "correct horse battery staple";

    private readonly ApiClient _api = new(factory.CreateClient());

    private static int ThisYear => TimeProvider.System.GetUtcNow().Year;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Registration_options_list_open_countries_and_the_current_policy_version()
    {
        await SetCountryAsync("AQ", adultAge: 18, blocked: true);
        await SetCountryAsync("JP", adultAge: 20, blocked: false);
        try
        {
            var response = await _api.Http.GetAsync(new Uri("/api/v1/auth/registration-options", UriKind.Relative), Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            body.GetProperty("privacyPolicyVersion").GetString().ShouldBe(Policy);
            var countries = body.GetProperty("countries").EnumerateArray()
                .ToDictionary(c => c.GetProperty("code").GetString()!, c => c.GetProperty("adultAge").GetInt32());
            countries.Count.ShouldBe(248);
            countries.ShouldNotContainKey("AQ");
            countries["JP"].ShouldBe(20);
            countries["ZA"].ShouldBe(18);
        }
        finally
        {
            await SetCountryAsync("AQ", adultAge: 18, blocked: false);
            await SetCountryAsync("JP", adultAge: 18, blocked: false);
        }
    }

    [Fact]
    public async Task Adult_registration_creates_user_account_learner_consent_and_sends_confirmation_email()
    {
        var email = NewEmail();

        var response = await RegisterAdultAsync(email, birthYear: 1990);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        await using var db = Db();
        var user = await db.Users.SingleAsync(u => u.Email == email, Ct);
        user.Kind.ShouldBe(UserKind.Holder);
        user.EmailConfirmed.ShouldBeFalse();
        (await RolesOfAsync(db, user.Id)).ShouldBe(["AccountHolder", "Learner"], ignoreOrder: true);

        var account = await db.Accounts.IgnoreQueryFilters().Include(a => a.Learners).Include(a => a.Consents)
            .SingleAsync(a => a.HolderUserId == user.Id, Ct);
        account.Type.ShouldBe(AccountType.Adult);
        account.CountryCode.ShouldBe("ZA");
        account.Learners.ShouldHaveSingleItem().UserId.ShouldBe(user.Id);
        account.Consents.ShouldHaveSingleItem().PolicyVersion.ShouldBe(Policy);

        var mail = await factory.Emails.WaitForAsync(email);
        mail.Subject.ShouldContain("confirm");
        mail.TextBody.ShouldContain($"http://app.test/confirm-email?userId={user.Id}&token=");
    }

    [Fact]
    public async Task Guardian_registration_creates_a_guardian_account_without_learners()
    {
        var email = NewEmail();

        var response = await _api.PostAsync("/api/v1/auth/register/guardian",
            new { email, password = GoodPassword, countryCode = "gb", privacyPolicyVersion = Policy });

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await using var db = Db();
        var user = await db.Users.SingleAsync(u => u.Email == email, Ct);
        (await RolesOfAsync(db, user.Id)).ShouldBe(["AccountHolder"]);
        var account = await db.Accounts.IgnoreQueryFilters().Include(a => a.Learners).Include(a => a.Consents)
            .SingleAsync(a => a.HolderUserId == user.Id, Ct);
        account.Type.ShouldBe(AccountType.Guardian);
        account.CountryCode.ShouldBe("GB");
        account.Learners.ShouldBeEmpty();
        account.Consents.ShouldHaveSingleItem().LearnerId.ShouldBeNull();
        await factory.Emails.WaitForAsync(email);
    }

    [Fact]
    public async Task Adult_registration_in_the_birth_year_edge_is_rejected_and_creates_nothing()
    {
        var email = NewEmail();

        // Born (thisYear - 18): could already be 18, but the youngest possible age is 17.
        var response = await RegisterAdultAsync(email, birthYear: ThisYear - 18);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiClient.ProblemAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("identity.under_adult_age");
        problem.GetProperty("errors").GetProperty("birthYear")[0].GetString().ShouldBe("identity.under_adult_age");
        await using var db = Db();
        (await db.Users.AnyAsync(u => u.Email == email, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Adult_registration_one_year_older_than_the_edge_is_accepted()
    {
        (await RegisterAdultAsync(NewEmail(), birthYear: ThisYear - 19)).StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Adult_age_follows_the_country_rule()
    {
        await SetCountryAsync("JP", adultAge: 20, blocked: false);
        try
        {
            var email = NewEmail();
            var response = await RegisterAdultAsync(email, birthYear: ThisYear - 20, country: "JP");

            (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.under_adult_age");
        }
        finally
        {
            await SetCountryAsync("JP", adultAge: 18, blocked: false);
        }
    }

    [Fact]
    public async Task Registration_from_a_blocked_country_is_rejected()
    {
        await SetCountryAsync("AQ", adultAge: 18, blocked: true);
        try
        {
            var response = await RegisterAdultAsync(NewEmail(), birthYear: 1990, country: "AQ");

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.country_blocked");
        }
        finally
        {
            await SetCountryAsync("AQ", adultAge: 18, blocked: false);
        }
    }

    [Fact]
    public async Task Unknown_country_is_rejected()
    {
        var response = await RegisterAdultAsync(NewEmail(), birthYear: 1990, country: "XX");

        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.country_unknown");
    }

    [Fact]
    public async Task Outdated_privacy_policy_version_is_rejected()
    {
        var response = await _api.PostAsync("/api/v1/auth/register/adult", new
        {
            email = NewEmail(), password = GoodPassword, displayName = "A", birthYear = 1990, countryCode = "ZA",
            privacyPolicyVersion = "2020-01",
        });

        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.policy_outdated");
    }

    [Fact]
    public async Task Short_password_is_rejected_with_a_field_error()
    {
        var response = await RegisterAdultAsync(NewEmail(), birthYear: 1990, password: "short pass");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiClient.ProblemAsync(response);
        problem.GetProperty("errors").GetProperty("password")[0].GetString().ShouldBe("identity.password_too_short");
    }

    [Fact]
    public async Task Invalid_fields_return_validation_problem_with_codes()
    {
        var response = await _api.PostAsync("/api/v1/auth/register/adult", new
        {
            email = "not-an-email", password = "", displayName = "", birthYear = 1800, countryCode = "ZAF",
            privacyPolicyVersion = "",
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiClient.ProblemAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("validation.failed");
        var errors = problem.GetProperty("errors");
        errors.GetProperty("email")[0].GetString().ShouldBe("identity.email_invalid");
        errors.GetProperty("password")[0].GetString().ShouldBe("identity.password_required");
        errors.GetProperty("displayName")[0].GetString().ShouldBe("identity.display_name_required");
        errors.GetProperty("birthYear")[0].GetString().ShouldBe("identity.birth_year_invalid");
        errors.GetProperty("countryCode")[0].GetString().ShouldBe("identity.country_unknown");
        errors.GetProperty("privacyPolicyVersion")[0].GetString().ShouldBe("identity.policy_not_accepted");
    }

    [Fact]
    public async Task Duplicate_email_looks_like_success_creates_nothing_and_emails_the_owner()
    {
        var email = NewEmail();
        (await RegisterAdultAsync(email, birthYear: 1990)).StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await factory.Emails.WaitForAsync(email, m => m.Subject.Contains("confirm", StringComparison.OrdinalIgnoreCase));

        var second = await _api.PostAsync("/api/v1/auth/register/guardian",
            new { email = email.ToUpperInvariant(), password = GoodPassword, countryCode = "ZA", privacyPolicyVersion = Policy });

        second.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var notice = await factory.Emails.WaitForAsync(email, m => m.Subject.Contains("already have an account", StringComparison.Ordinal));
        notice.TextBody.ShouldContain("http://app.test/forgot-password");
        var normalized = email.ToUpperInvariant();
        await using var db = Db();
        (await db.Users.CountAsync(u => u.NormalizedEmail == normalized, Ct)).ShouldBe(1);
        (await db.Accounts.IgnoreQueryFilters().CountAsync(Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Confirmation_link_confirms_the_email_and_can_be_used_twice()
    {
        var email = NewEmail();
        await RegisterAdultAsync(email, birthYear: 1990);
        var (userId, token) = ParseLink(await factory.Emails.WaitForAsync(email));

        var first = await _api.PostAsync("/api/v1/auth/confirm-email", new { userId, token });
        var again = await _api.PostAsync("/api/v1/auth/confirm-email", new { userId, token });

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        again.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await using var db = Db();
        (await db.Users.SingleAsync(u => u.Id == userId, Ct)).EmailConfirmed.ShouldBeTrue();
    }

    [Fact]
    public async Task Tampered_token_and_unknown_user_get_the_same_error()
    {
        var email = NewEmail();
        await RegisterAdultAsync(email, birthYear: 1990);
        var (userId, token) = ParseLink(await factory.Emails.WaitForAsync(email));

        var tampered = await _api.PostAsync("/api/v1/auth/confirm-email", new { userId, token = token[..^4] + "AAAA" });
        var unknown = await _api.PostAsync("/api/v1/auth/confirm-email", new { userId = Guid.CreateVersion7(), token });
        var garbage = await _api.PostAsync("/api/v1/auth/confirm-email", new { userId, token = "%%%not base64%%%" });

        foreach (var response in new[] { tampered, unknown, garbage })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("identity.confirmation_invalid");
        }

        await using var db = Db();
        (await db.Users.SingleAsync(u => u.Id == userId, Ct)).EmailConfirmed.ShouldBeFalse();
    }

    [Fact]
    public async Task Resend_sends_a_new_link_only_to_unconfirmed_holders_and_always_returns_202()
    {
        var email = NewEmail();
        await RegisterAdultAsync(email, birthYear: 1990);
        await factory.Emails.WaitForAsync(email);

        var resend = await _api.PostAsync("/api/v1/auth/resend-confirmation", new { email });
        resend.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await WaitUntilAsync(() => factory.Emails.To(email).Count == 2);

        var nobody = NewEmail();
        (await _api.PostAsync("/api/v1/auth/resend-confirmation", new { email = nobody })).StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await factory.Emails.ShouldReceiveNothingAsync(nobody);
    }

    [Fact]
    public async Task Resend_for_a_confirmed_email_sends_nothing()
    {
        var email = NewEmail();
        await RegisterAdultAsync(email, birthYear: 1990);
        var (userId, token) = ParseLink(await factory.Emails.WaitForAsync(email));
        await _api.PostAsync("/api/v1/auth/confirm-email", new { userId, token });

        (await _api.PostAsync("/api/v1/auth/resend-confirmation", new { email })).StatusCode.ShouldBe(HttpStatusCode.Accepted);

        await Task.Delay(2500, Ct);
        factory.Emails.To(email).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Writes_without_the_antiforgery_token_are_rejected()
    {
        var email = NewEmail();

        var response = await _api.PostWithoutAntiforgeryAsync("/api/v1/auth/register/adult", new
        {
            email, password = GoodPassword, displayName = "A", birthYear = 1990, countryCode = "ZA", privacyPolicyVersion = Policy,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiClient.ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("antiforgery.invalid");
        await using var db = Db();
        (await db.Users.AnyAsync(u => u.Email == email, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Auth_endpoints_are_rate_limited_per_ip()
    {
        using var strict = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AuthPermitLimit", "3"));
        var api = new ApiClient(strict.CreateClient());

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            statuses.Add((await api.PostAsync("/api/v1/auth/resend-confirmation", new { email = NewEmail() })).StatusCode);
        }

        statuses.Take(3).ShouldAllBe(s => s == HttpStatusCode.Accepted);
        statuses[3].ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private Task<HttpResponseMessage> RegisterAdultAsync(
        string email, int birthYear, string country = "ZA", string password = GoodPassword) =>
        _api.PostAsync("/api/v1/auth/register/adult", new
        {
            email, password, displayName = "Test Learner", birthYear, countryCode = country, privacyPolicyVersion = Policy,
        });

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private static (Guid UserId, string Token) ParseLink(Modules.Notifications.EmailMessage mail)
    {
        var match = LinkPattern().Match(mail.TextBody);
        match.Success.ShouldBeTrue();
        return (Guid.Parse(match.Groups["id"].Value), Uri.UnescapeDataString(match.Groups["token"].Value));
    }

    [GeneratedRegex(@"confirm-email\?userId=(?<id>[0-9a-f-]+)&token=(?<token>[^\s]+)")]
    private static partial Regex LinkPattern();

    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutSeconds = 10)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Condition not met in time.");
            }

            await Task.Delay(50);
        }
    }

    private static async Task<string[]> RolesOfAsync(IdentityModuleDbContext db, Guid userId) =>
        await db.UserRoles.Where(ur => ur.UserId == userId)
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
            .ToArrayAsync(Ct);

    private async Task SetCountryAsync(string code, int adultAge, bool blocked)
    {
        await using var db = Db();
        await db.CountryRules.Where(c => c.CountryCode == code).ExecuteUpdateAsync(s => s
            .SetProperty(c => c.AdultAge, adultAge)
            .SetProperty(c => c.IsBlocked, blocked), Ct);
    }

    private IdentityModuleDbContext Db()
    {
        var builder = new DbContextOptionsBuilder<IdentityModuleDbContext>();
        builder.UseIdentityDatabase(factory.ConnectionString);
        return new IdentityModuleDbContext(builder.Options, new NoAccount());
    }

    private sealed class NoAccount : ICurrentAccount
    {
        public Guid? UserId => null;

        public Guid? AccountId => null;
    }
}
