namespace EnglishSchool.Modules.Identity.Contracts;

/// <summary>What other modules may ask Identity directly. Results are never stored in events or the outbox.</summary>
public interface IIdentityModule
{
    /// <summary>
    /// Creates a fresh email-confirmation token for an account holder whose email is not yet confirmed.
    /// Returns null if the user does not exist, has no email, or is already confirmed.
    /// </summary>
    Task<EmailConfirmationToken?> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The user's email address, or null if they have none (children) or do not exist.</summary>
    Task<string?> GetEmailAddressAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>A confirmation token, already URL-safe, for <see cref="Email"/>.</summary>
public sealed record EmailConfirmationToken(Guid UserId, string Email, string Token);
