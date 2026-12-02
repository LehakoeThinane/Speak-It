using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Identity.UnitTests.Infrastructure;

public sealed class KindAwarePasswordValidatorTests
{
    private readonly KindAwarePasswordValidator _validator = new();

    [Theory]
    [InlineData("482915")]
    [InlineData("102938")]
    [InlineData("112233")]
    [InlineData("135790")]
    public void Six_digit_non_trivial_pins_are_accepted(string pin)
    {
        KindAwarePasswordValidator.ValidatePin(pin).Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("１２３４５６")] // full-width digits are not ASCII digits
    public void Pins_that_are_not_exactly_six_ascii_digits_are_rejected(string? pin)
    {
        var result = KindAwarePasswordValidator.ValidatePin(pin);

        result.Succeeded.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe(KindAwarePasswordValidator.PinLengthCode);
    }

    [Theory]
    [InlineData("000000")]
    [InlineData("777777")]
    [InlineData("123456")]
    [InlineData("456789")]
    [InlineData("012345")]
    [InlineData("987654")]
    [InlineData("543210")]
    public void Trivial_pins_are_rejected(string pin)
    {
        var result = KindAwarePasswordValidator.ValidatePin(pin);

        result.Succeeded.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe(KindAwarePasswordValidator.PinTrivialCode);
    }

    [Fact]
    public async Task Child_users_get_the_pin_rule()
    {
        var child = new ApplicationUser { Kind = UserKind.Child, UserName = "sipho" };

        (await _validator.ValidateAsync(CreateManager(), child, "482915")).Succeeded.ShouldBeTrue();
        (await _validator.ValidateAsync(CreateManager(), child, "a-long-Passw0rd!")).Succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task Other_users_get_the_normal_password_policy()
    {
        var holder = new ApplicationUser { Kind = UserKind.Holder, UserName = "a@example.com" };
        var manager = CreateManager(o => o.Password.RequiredLength = 12);

        (await _validator.ValidateAsync(manager, holder, "482915")).Succeeded.ShouldBeFalse();
        (await _validator.ValidateAsync(manager, holder, "correct horse battery")).Succeeded.ShouldBeTrue();
    }

    private static UserManager<ApplicationUser> CreateManager(Action<IdentityOptions>? configure = null)
    {
        var options = new IdentityOptions();
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        configure?.Invoke(options);

        return new UserManager<ApplicationUser>(
            new NullUserStore(), Options.Create(options), null!, [], [], null!, null!, null!, null!);
    }

    private sealed class NullUserStore : IUserStore<ApplicationUser>
    {
        public void Dispose()
        {
        }

        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(user.Id.ToString());

        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(user.UserName);

        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(user.NormalizedUserName);

        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);

        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) => Task.FromResult<ApplicationUser?>(null);

        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) => Task.FromResult<ApplicationUser?>(null);
    }
}
