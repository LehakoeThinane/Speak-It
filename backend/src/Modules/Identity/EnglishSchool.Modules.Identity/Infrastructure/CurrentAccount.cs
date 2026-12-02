using System.Security.Claims;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>Claim types Identity adds to the session cookie.</summary>
public static class IdentityClaimTypes
{
    public const string AccountId = "es:account_id";
    public const string LearnerId = "es:learner_id";
    public const string UserKind = "es:user_kind";
}

/// <summary>Reads the caller's user and account IDs from the session claims.</summary>
internal sealed class ClaimsCurrentAccount(IHttpContextAccessor httpContextAccessor) : ICurrentAccount
{
    public Guid? UserId => ReadGuid(ClaimTypes.NameIdentifier);

    public Guid? AccountId => ReadGuid(IdentityClaimTypes.AccountId);

    private Guid? ReadGuid(string claimType) =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(claimType), out var id) ? id : null;
}

/// <summary>No caller: used at design time and by code that runs outside a request.</summary>
internal sealed class NoCurrentAccount : ICurrentAccount
{
    public static readonly NoCurrentAccount Instance = new();

    public Guid? UserId => null;

    public Guid? AccountId => null;
}

/// <summary>Lets <c>dotnet ef</c> build the context without the app (migrations only; never connects).</summary>
internal sealed class IdentityDesignTimeFactory : IDesignTimeDbContextFactory<IdentityModuleDbContext>
{
    public IdentityModuleDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<IdentityModuleDbContext>();
        builder.UseIdentityDatabase("Host=localhost;Database=englishschool_design_time");
        return new IdentityModuleDbContext(builder.Options, NoCurrentAccount.Instance);
    }
}
