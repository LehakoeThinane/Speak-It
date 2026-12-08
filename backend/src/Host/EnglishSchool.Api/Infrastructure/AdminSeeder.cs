using System.Globalization;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Persistence;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>
/// <c>dotnet run --project backend/src/Host/EnglishSchool.Api -- seed-admin you@example.com</c>: applies migrations,
/// creates the first admin and prints their invitation link. The web server is not started.
/// </summary>
internal static class AdminSeeder
{
    public static async Task<int> RunAsync(WebApplication app, string email)
    {
        var ct = CancellationToken.None;
        foreach (var database in app.Services.GetServices<IModuleDatabase>())
        {
            await database.MigrateAsync(ct);
        }

        var token = await StaffSeeding.SeedAdminAsync(app.Services, email, ct);
        if (token is null)
        {
            await Console.Error.WriteLineAsync($"A user with the email {email} already exists. Nothing was changed.");
            return 1;
        }

        var baseUrl = (app.Configuration["Email:AppBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var link = string.Create(
            CultureInfo.InvariantCulture,
            $"{baseUrl}/accept-invitation?userId={token.UserId}&token={Uri.EscapeDataString(token.Token)}");

        Console.WriteLine($"Admin created for {token.Email}. Open this link within 24 hours to choose a password:");
        Console.WriteLine(link);
        return 0;
    }
}
