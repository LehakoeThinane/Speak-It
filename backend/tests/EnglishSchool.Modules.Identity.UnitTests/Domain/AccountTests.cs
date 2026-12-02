using System.Net;
using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Domain;

namespace EnglishSchool.Modules.Identity.UnitTests.Domain;

public sealed class AccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly CountryRule SouthAfrica = new("ZA");
    private static readonly IPAddress Ip = IPAddress.Parse("203.0.113.7");

    [Fact]
    public void Adult_account_holds_its_holder_as_the_only_learner_with_consent()
    {
        var userId = Guid.CreateVersion7();

        var account = Account.CreateAdult(userId, SouthAfrica, "  Thandi  ", 1990, "2026-11", Ip, Now).Value;

        account.Type.ShouldBe(AccountType.Adult);
        account.HolderUserId.ShouldBe(userId);
        account.CountryCode.ShouldBe("ZA");
        var learner = account.Learners.ShouldHaveSingleItem();
        learner.UserId.ShouldBe(userId);
        learner.DisplayName.ShouldBe("Thandi");
        learner.SignInType.ShouldBe(SignInType.OwnLogin);
        learner.IsMinorIn(SouthAfrica, Now).ShouldBeFalse();
        var consent = account.Consents.ShouldHaveSingleItem();
        consent.LearnerId.ShouldBe(learner.Id);
        consent.ConsentType.ShouldBe(ConsentType.PrivacyPolicy);
        consent.PolicyVersion.ShouldBe("2026-11");
        consent.IpAddress.ShouldBe(Ip);
    }

    [Fact]
    public void Adult_account_raises_registered_learner_added_and_consent_given()
    {
        var account = Account.CreateAdult(Guid.CreateVersion7(), SouthAfrica, "Thandi", 1990, "2026-11", Ip, Now).Value;

        account.DomainEvents.Select(e => e.GetType())
            .ShouldBe([typeof(AccountRegistered), typeof(LearnerAdded), typeof(ConsentGiven)]);
        var registered = account.DomainEvents.OfType<AccountRegistered>().Single();
        registered.AccountId.ShouldBe(account.Id);
        registered.AccountType.ShouldBe("Adult");
    }

    [Fact]
    public void Adult_sign_up_below_adult_age_is_rejected_with_the_year_they_can_sign_up()
    {
        var result = Account.CreateAdult(Guid.CreateVersion7(), SouthAfrica, "Teen", 2008, "2026-11", Ip, Now);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("identity.under_adult_age");
        result.Error.Message.ShouldContain("January 2027");
        result.Error.Fields!.ShouldContainKey("birthYear");
    }

    [Fact]
    public void Adult_sign_up_from_a_blocked_country_is_rejected()
    {
        var blocked = new CountryRule("KP", isBlocked: true);

        var result = Account.CreateAdult(Guid.CreateVersion7(), blocked, "X", 1990, "2026-11", Ip, Now);

        result.Error!.Code.ShouldBe("identity.country_blocked");
    }

    [Fact]
    public void Adult_sign_up_with_an_implausible_birth_year_is_rejected()
    {
        Account.CreateAdult(Guid.CreateVersion7(), SouthAfrica, "X", 1800, "2026-11", Ip, Now)
            .Error!.Code.ShouldBe("identity.birth_year_invalid");
    }

    [Fact]
    public void Guardian_account_has_no_learners_and_records_account_level_consent()
    {
        var userId = Guid.CreateVersion7();

        var account = Account.CreateGuardian(userId, SouthAfrica, "2026-11", Ip, Now).Value;

        account.Type.ShouldBe(AccountType.Guardian);
        account.Learners.ShouldBeEmpty();
        var consent = account.Consents.ShouldHaveSingleItem();
        consent.LearnerId.ShouldBeNull();
        consent.GivenByUserId.ShouldBe(userId);
        account.DomainEvents.Select(e => e.GetType()).ShouldBe([typeof(AccountRegistered), typeof(ConsentGiven)]);
    }

    [Fact]
    public void Guardian_adds_a_child_with_guardian_consent()
    {
        var guardianId = Guid.CreateVersion7();
        var childUserId = Guid.CreateVersion7();
        var account = Account.CreateGuardian(guardianId, SouthAfrica, "2026-11", Ip, Now).Value;
        account.ClearDomainEvents();

        var child = account.AddChild(childUserId, "Sipho", 2016, SouthAfrica, "2026-11", Ip, Now).Value;

        child.SignInType.ShouldBe(SignInType.ChildPin);
        child.UserId.ShouldBe(childUserId);
        child.IsMinorIn(SouthAfrica, Now).ShouldBeTrue();
        var consent = account.Consents.Single(c => c.LearnerId == child.Id);
        consent.ConsentType.ShouldBe(ConsentType.GuardianConsentForChild);
        consent.GivenByUserId.ShouldBe(guardianId);
        account.DomainEvents.Select(e => e.GetType()).ShouldBe([typeof(LearnerAdded), typeof(ConsentGiven)]);
    }

    [Fact]
    public void Adult_accounts_cannot_add_children()
    {
        var account = Account.CreateAdult(Guid.CreateVersion7(), SouthAfrica, "Thandi", 1990, "2026-11", Ip, Now).Value;

        account.AddChild(Guid.CreateVersion7(), "Kid", 2016, SouthAfrica, "2026-11", Ip, Now)
            .Error!.Code.ShouldBe("identity.not_guardian");
    }

    [Fact]
    public void A_certain_adult_cannot_be_added_as_a_child()
    {
        var account = Account.CreateGuardian(Guid.CreateVersion7(), SouthAfrica, "2026-11", Ip, Now).Value;

        account.AddChild(Guid.CreateVersion7(), "Grown", 2000, SouthAfrica, "2026-11", Ip, Now)
            .Error!.Code.ShouldBe("identity.child_is_adult");
    }

    [Fact]
    public void A_child_in_the_ambiguous_year_can_still_be_added()
    {
        var account = Account.CreateGuardian(Guid.CreateVersion7(), SouthAfrica, "2026-11", Ip, Now).Value;

        account.AddChild(Guid.CreateVersion7(), "Almost", 2008, SouthAfrica, "2026-11", Ip, Now).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Events_carry_no_personal_data()
    {
        var account = Account.CreateAdult(Guid.CreateVersion7(), SouthAfrica, "Very Unique Name", 1990, "2026-11", Ip, Now).Value;

        foreach (var e in account.DomainEvents)
        {
            System.Text.Json.JsonSerializer.Serialize(e, e.GetType()).ShouldNotContain("Very Unique Name");
            System.Text.Json.JsonSerializer.Serialize(e, e.GetType()).ShouldNotContain("203.0.113.7");
        }
    }
}
