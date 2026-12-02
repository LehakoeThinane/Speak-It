using System.Net;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.IntegrationTests.Identity;

/// <summary>The Identity schema on real PostgreSQL: migration, seed data, mapping round-trip and account scoping.</summary>
public sealed class IdentityPersistenceTests(ApiFactory factory)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Migration_seeds_every_country_at_adult_age_18_and_the_four_roles()
    {
        _ = factory.Services; // host start applies migrations
        await using var db = CreateContext(accountId: null);

        var countries = await db.CountryRules.ToListAsync(TestContext.Current.CancellationToken);
        countries.Count.ShouldBe(249);
        countries.ShouldAllBe(c => c.AdultAge == 18 && !c.IsBlocked);

        var roles = await db.Roles.Select(r => r.Name).ToListAsync(TestContext.Current.CancellationToken);
        roles.ShouldBe(["AccountHolder", "Learner", "Tutor", "Admin"], ignoreOrder: true);
    }

    [Fact]
    public async Task Account_with_learner_consent_and_outbox_events_is_saved_in_one_go()
    {
        _ = factory.Services;
        var userId = await CreateUserAsync(UserKind.Holder);

        Guid accountId;
        await using (var db = CreateContext(accountId: null))
        {
            var country = await db.CountryRules.SingleAsync(c => c.CountryCode == "ZA", TestContext.Current.CancellationToken);
            var account = Account.CreateAdult(userId, country, "Thandi", 1990, "2026-11", IPAddress.Parse("203.0.113.9"), Now).Value;
            accountId = account.Id;
            db.Accounts.Add(account);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var read = CreateContext(accountId);
        var saved = await read.Accounts.Include(a => a.Learners).Include(a => a.Consents)
            .SingleAsync(TestContext.Current.CancellationToken);
        saved.Learners.ShouldHaveSingleItem().DisplayName.ShouldBe("Thandi");
        saved.Consents.ShouldHaveSingleItem().IpAddress.ShouldBe(IPAddress.Parse("203.0.113.9"));

        var events = (await read.Set<OutboxMessage>().ToListAsync(TestContext.Current.CancellationToken))
            .Where(m => m.Payload.Contains(accountId.ToString(), StringComparison.Ordinal))
            .Select(m => m.Type.Split(',')[0].Split('.')[^1])
            .ToList();
        events.ShouldBe(["AccountRegistered", "LearnerAdded", "ConsentGiven"], ignoreOrder: true);
    }

    [Fact]
    public async Task Queries_only_see_the_current_accounts_data()
    {
        _ = factory.Services;
        var (accountA, learnerA) = await CreateGuardianWithChildAsync();
        var (accountB, learnerB) = await CreateGuardianWithChildAsync();

        await using var asA = CreateContext(accountA);
        (await asA.Accounts.Select(a => a.Id).ToListAsync(TestContext.Current.CancellationToken)).ShouldBe([accountA]);
        (await asA.Learners.Select(l => l.Id).ToListAsync(TestContext.Current.CancellationToken)).ShouldBe([learnerA]);
        (await asA.Learners.AnyAsync(l => l.Id == learnerB, TestContext.Current.CancellationToken)).ShouldBeFalse();
        (await asA.ConsentRecords.AllAsync(c => c.AccountId == accountA, TestContext.Current.CancellationToken)).ShouldBeTrue();

        await using var asB = CreateContext(accountB);
        (await asB.Learners.FindAsync([learnerA], TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task Without_a_current_account_scoped_queries_return_nothing()
    {
        _ = factory.Services;
        await CreateGuardianWithChildAsync();

        await using var anonymous = CreateContext(accountId: null);

        (await anonymous.Accounts.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await anonymous.Learners.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await anonymous.Learners.IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken)).ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task A_user_can_hold_only_one_account()
    {
        _ = factory.Services;
        var userId = await CreateUserAsync(UserKind.Holder);
        await using var db = CreateContext(accountId: null);
        var country = await db.CountryRules.SingleAsync(c => c.CountryCode == "ZA", TestContext.Current.CancellationToken);

        db.Accounts.Add(Account.CreateGuardian(userId, country, "2026-11", null, Now).Value);
        db.Accounts.Add(Account.CreateGuardian(userId, country, "2026-11", null, Now).Value);

        await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    private async Task<(Guid AccountId, Guid LearnerId)> CreateGuardianWithChildAsync()
    {
        var guardianId = await CreateUserAsync(UserKind.Holder);
        var childId = await CreateUserAsync(UserKind.Child);

        await using var db = CreateContext(accountId: null);
        var country = await db.CountryRules.SingleAsync(c => c.CountryCode == "GB", TestContext.Current.CancellationToken);
        var account = Account.CreateGuardian(guardianId, country, "2026-11", null, Now).Value;
        var child = account.AddChild(childId, "Kid", 2016, country, "2026-11", null, Now).Value;
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (account.Id, child.Id);
    }

    private async Task<Guid> CreateUserAsync(UserKind kind)
    {
        await using var db = CreateContext(accountId: null);
        var id = Guid.CreateVersion7();
        var name = $"user-{id:N}";
        db.Users.Add(new ApplicationUser
        {
            Id = id,
            Kind = kind,
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString(),
            CreatedAt = Now,
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return id;
    }

    private IdentityModuleDbContext CreateContext(Guid? accountId)
    {
        var builder = new DbContextOptionsBuilder<IdentityModuleDbContext>();
        builder.UseIdentityDatabase(factory.ConnectionString)
            .AddInterceptors(new OutboxInterceptor(new OutboxSignal(), TimeProvider.System));
        return new IdentityModuleDbContext(builder.Options, new FixedAccount(accountId));
    }

    private sealed class FixedAccount(Guid? accountId) : ICurrentAccount
    {
        public Guid? UserId => null;

        public Guid? AccountId => accountId;
    }
}
