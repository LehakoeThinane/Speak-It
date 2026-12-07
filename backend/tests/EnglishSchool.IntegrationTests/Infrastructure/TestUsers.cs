using System.Net;
using System.Text.RegularExpressions;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.IntegrationTests.Infrastructure;

/// <summary>Creates users the way the product does (through the API), plus a direct path for children until step 10.</summary>
public static partial class TestUsers
{
    public const string Password = "correct horse battery staple";
    public const string Policy = "2026-12";

    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    /// <summary>Registers an adult through the API and confirms the email from the link that was sent.</summary>
    public static async Task<string> ConfirmedAdultAsync(ApiFactory factory, ApiClient api)
    {
        var email = NewEmail();
        var response = await api.PostAsync("/api/v1/auth/register/adult", new
        {
            email, password = Password, displayName = "Test Adult", birthYear = 1990, countryCode = "ZA", privacyPolicyVersion = Policy,
        });
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await ConfirmAsync(factory, api, email);
        return email;
    }

    /// <summary>Registers a guardian through the API and confirms the email.</summary>
    public static async Task<string> ConfirmedGuardianAsync(ApiFactory factory, ApiClient api)
    {
        var email = NewEmail();
        var response = await api.PostAsync("/api/v1/auth/register/guardian",
            new { email, password = Password, countryCode = "ZA", privacyPolicyVersion = Policy });
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        await ConfirmAsync(factory, api, email);
        return email;
    }

    public static async Task ConfirmAsync(ApiFactory factory, ApiClient api, string email)
    {
        var mail = await factory.Emails.WaitForAsync(email, m => m.TextBody.Contains("confirm-email", StringComparison.Ordinal));
        var (userId, token) = ParseLink(mail.TextBody, "confirm-email");
        (await api.PostAsync("/api/v1/auth/confirm-email", new { userId, token })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Adds a child to a guardian's account directly through the domain and UserManager.
    /// (Step 10 adds the API endpoint; this keeps sign-in tests independent of it.)
    /// </summary>
    public static async Task<string> ChildOfAsync(ApiFactory factory, string guardianEmail, string pin = "482915")
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();

        var guardian = await users.FindByEmailAsync(guardianEmail) ?? throw new InvalidOperationException("No guardian.");
        var account = await db.Accounts.IgnoreQueryFilters().SingleAsync(a => a.HolderUserId == guardian.Id);
        var country = await db.CountryRules.SingleAsync(c => c.CountryCode == account.CountryCode);

        var username = $"kid{Guid.NewGuid():N}"[..20];
        var child = new ApplicationUser
        {
            Id = Guid.CreateVersion7(), Kind = UserKind.Child, UserName = username, CreatedAt = DateTimeOffset.UtcNow,
        };
        (await users.CreateAsync(child, pin)).Succeeded.ShouldBeTrue();
        (await users.AddToRoleAsync(child, Roles.Learner)).Succeeded.ShouldBeTrue();
        account.AddChild(child.Id, "Test Child", 2016, country, Policy, null, DateTimeOffset.UtcNow).IsSuccess.ShouldBeTrue();
        await db.SaveChangesAsync();
        return username;
    }

    public static (Guid UserId, string Token) ParseLink(string body, string path)
    {
        var match = Regex.Match(body, path + @"\?userId=(?<id>[0-9a-f-]+)&token=(?<token>[^\s]+)");
        match.Success.ShouldBeTrue($"No {path} link in email.");
        return (Guid.Parse(match.Groups["id"].Value), Uri.UnescapeDataString(match.Groups["token"].Value));
    }
}
