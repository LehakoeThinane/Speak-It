using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Cookie sessions (ADR 0004): HttpOnly, SameSite=Lax, Secure over HTTPS, 14-day sliding expiry for email users.
/// Children get an 8-hour session that is never extended (set at sign-in). The API never redirects to a login page:
/// it answers 401/403 with Problem Details.
/// </summary>
internal static class SessionSetup
{
    public const string CookieName = "es_session";
    public static readonly TimeSpan HolderSession = TimeSpan.FromDays(14);
    public static readonly TimeSpan ChildSession = TimeSpan.FromHours(8);

    public static IServiceCollection AddSessions(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies(cookies => cookies.ApplicationCookie?.Configure(options =>
            {
                options.Cookie.Name = CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = HolderSession;
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context => WriteProblemAsync(
                    context, StatusCodes.Status401Unauthorized, "unauthorized", "You need to sign in.");
                options.Events.OnRedirectToAccessDenied = context => WriteProblemAsync(
                    context, StatusCodes.Status403Forbidden, "forbidden", "You are not allowed to do this.");
            }));

        // Sessions end within 10 minutes of a password or PIN change (security stamp). When the session is rebuilt,
        // keep the "signed in with two-factor" marker, or staff would lose access mid-session.
        services.Configure<SecurityStampValidatorOptions>(o =>
        {
            o.ValidationInterval = TimeSpan.FromMinutes(10);
            o.OnRefreshingPrincipal = context =>
            {
                var mfa = context.CurrentPrincipal?.FindFirst(c => c.Type == TwoFactorClaim.Type && c.Value == TwoFactorClaim.Value);
                if (mfa is not null && context.NewPrincipal?.Identity is ClaimsIdentity identity && !identity.HasClaim(mfa.Type, mfa.Value))
                {
                    identity.AddClaim(new Claim(mfa.Type, mfa.Value));
                }

                return Task.CompletedTask;
            };
        });

        return services;
    }

    private static async Task WriteProblemAsync(
        RedirectContext<CookieAuthenticationOptions> context, int status, string code, string title)
    {
        context.Response.StatusCode = status;
        var problems = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } },
        });
    }

    /// <summary>A child's session: browser-session cookie, hard 8-hour limit, never extended.</summary>
    public static AuthenticationProperties ChildSessionProperties(DateTimeOffset now) => new()
    {
        IsPersistent = false,
        AllowRefresh = false,
        ExpiresUtc = now + ChildSession,
    };
}
