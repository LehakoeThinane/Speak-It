namespace EnglishSchool.Modules.Identity.Contracts;

/// <summary>What other modules may ask Identity directly. Results are never stored in events or the outbox.</summary>
public interface IIdentityModule
{
    /// <summary>
    /// Creates a fresh email-confirmation token for an account holder whose email is not yet confirmed.
    /// Returns null if the user does not exist, has no email, or is already confirmed.
    /// </summary>
    Task<EmailConfirmationToken?> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a password-reset token for an email user (holder or staff). Returns null for children (guardians reset
    /// their PINs) and for unknown users.
    /// </summary>
    Task<EmailConfirmationToken?> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a token for an invited staff member who has not accepted yet (it doubles as their first password-set
    /// token). Returns null for anyone else, so a retried delivery after acceptance sends nothing.
    /// </summary>
    Task<EmailConfirmationToken?> CreateStaffInvitationTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The user's email address, or null if they have none (children) or do not exist.</summary>
    Task<string?> GetEmailAddressAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// An account's holder and learners, or null if there is no such account. Pass an account ID you already trust
    /// (the caller's own, from <c>ICurrentAccount</c>): this does not check who is asking.
    /// </summary>
    Task<AccountMembers?> GetAccountMembersAsync(Guid accountId, CancellationToken cancellationToken);
}

/// <summary>Who is in an account: the paying holder and its learners (IDs only).</summary>
public sealed record AccountMembers(Guid AccountId, Guid HolderUserId, IReadOnlyList<AccountLearner> Learners);

/// <summary>A learner and their own Identity user (for an adult, the holder's user).</summary>
public sealed record AccountLearner(Guid LearnerId, Guid UserId);

/// <summary>A one-time token (email confirmation or password reset), already URL-safe, for <see cref="Email"/>.</summary>
public sealed record EmailConfirmationToken(Guid UserId, string Email, string Token);
