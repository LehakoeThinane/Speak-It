using EnglishSchool.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>
/// Replaces Identity's default password validator. Children's passwords are 6-digit PINs (ADR 0007): exactly six
/// digits, not all the same, and not a straight run up or down. Everyone else gets the normal password policy.
/// </summary>
public sealed class KindAwarePasswordValidator(IdentityErrorDescriber? describer = null)
    : PasswordValidator<ApplicationUser>(describer)
{
    public const string PinLengthCode = "PinMustBeSixDigits";
    public const string PinTrivialCode = "PinTooSimple";

    public override Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.Kind == UserKind.Child
            ? Task.FromResult(ValidatePin(password))
            : base.ValidateAsync(manager, user, password);
    }

    internal static IdentityResult ValidatePin(string? pin)
    {
        if (pin is not { Length: 6 } || !pin.All(char.IsAsciiDigit))
        {
            return IdentityResult.Failed(new IdentityError { Code = PinLengthCode, Description = "The PIN must be exactly 6 digits." });
        }

        return IsTrivial(pin)
            ? IdentityResult.Failed(new IdentityError { Code = PinTrivialCode, Description = "The PIN is too easy to guess." })
            : IdentityResult.Success;
    }

    /// <summary>All the same digit (111111), or a straight run up (123456) or down (987654).</summary>
    internal static bool IsTrivial(string pin)
    {
        var allSame = pin.All(c => c == pin[0]);
        var ascending = true;
        var descending = true;

        for (var i = 1; i < pin.Length; i++)
        {
            var step = pin[i] - pin[i - 1];
            ascending &= step == 1;
            descending &= step == -1;
        }

        return allSame || ascending || descending;
    }
}
