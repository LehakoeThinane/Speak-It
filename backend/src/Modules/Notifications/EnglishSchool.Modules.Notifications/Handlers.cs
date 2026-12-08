using System.Globalization;
using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.SharedKernel.Events;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Notifications;

/// <summary>Sends the confirmation email for a new account holder. Asks Identity for a fresh token.</summary>
internal sealed class SendConfirmationOnAccountRegistered(ConfirmationEmails emails)
    : IIntegrationEventHandler<AccountRegistered>
{
    public Task HandleAsync(AccountRegistered integrationEvent, CancellationToken cancellationToken) =>
        emails.SendAsync(integrationEvent.HolderUserId, cancellationToken);
}

/// <summary>Sends the confirmation email again when asked.</summary>
internal sealed class SendConfirmationOnRequest(ConfirmationEmails emails)
    : IIntegrationEventHandler<EmailConfirmationRequested>
{
    public Task HandleAsync(EmailConfirmationRequested integrationEvent, CancellationToken cancellationToken) =>
        emails.SendAsync(integrationEvent.UserId, cancellationToken);
}

/// <summary>Tells the owner of an email that someone tried to register with it.</summary>
internal sealed class SendAlreadyRegisteredNotice(
    IIdentityModule identity, IEmailSender sender, IOptions<EmailOptions> options)
    : IIntegrationEventHandler<ExistingAccountSignUpAttempted>
{
    public async Task HandleAsync(ExistingAccountSignUpAttempted integrationEvent, CancellationToken cancellationToken)
    {
        var email = await identity.GetEmailAddressAsync(integrationEvent.UserId, cancellationToken);
        if (email is null)
        {
            return;
        }

        var baseUrl = options.Value.AppBaseUrl.TrimEnd('/');
        await sender.SendAsync(
            Templates.AlreadyRegistered(email, $"{baseUrl}/sign-in", $"{baseUrl}/forgot-password"), cancellationToken);
    }
}

/// <summary>Sends the password-reset link. Asks Identity for a fresh token; children never get one.</summary>
internal sealed class SendPasswordResetLink(IIdentityModule identity, IEmailSender sender, IOptions<EmailOptions> options)
    : IIntegrationEventHandler<PasswordResetRequested>
{
    public async Task HandleAsync(PasswordResetRequested integrationEvent, CancellationToken cancellationToken)
    {
        var token = await identity.CreatePasswordResetTokenAsync(integrationEvent.UserId, cancellationToken);
        if (token is null)
        {
            return;
        }

        var link = string.Create(
            CultureInfo.InvariantCulture,
            $"{options.Value.AppBaseUrl.TrimEnd('/')}/reset-password?userId={token.UserId}&token={Uri.EscapeDataString(token.Token)}");

        await sender.SendAsync(Templates.ResetPassword(token.Email, link), cancellationToken);
    }
}

/// <summary>
/// Sends a staff invitation link. Asks Identity for a fresh token; once the invitation is accepted Identity returns
/// none, so a retried delivery sends nothing.
/// </summary>
internal sealed class SendStaffInvitation(IIdentityModule identity, IEmailSender sender, IOptions<EmailOptions> options)
    : IIntegrationEventHandler<StaffInvited>
{
    public async Task HandleAsync(StaffInvited integrationEvent, CancellationToken cancellationToken)
    {
        var token = await identity.CreateStaffInvitationTokenAsync(integrationEvent.UserId, cancellationToken);
        if (token is null)
        {
            return;
        }

        var link = string.Create(
            CultureInfo.InvariantCulture,
            $"{options.Value.AppBaseUrl.TrimEnd('/')}/accept-invitation?userId={token.UserId}&token={Uri.EscapeDataString(token.Token)}");

        await sender.SendAsync(Templates.StaffInvitation(token.Email, link), cancellationToken);
    }
}

internal sealed class ConfirmationEmails(IIdentityModule identity, IEmailSender sender, IOptions<EmailOptions> options)
{
    /// <summary>
    /// Sends a confirmation link if the user still needs one. Already-confirmed users get nothing, so a retried
    /// delivery after confirmation is harmless.
    /// </summary>
    public async Task SendAsync(Guid userId, CancellationToken cancellationToken)
    {
        var token = await identity.CreateEmailConfirmationTokenAsync(userId, cancellationToken);
        if (token is null)
        {
            return;
        }

        var link = string.Create(
            CultureInfo.InvariantCulture,
            $"{options.Value.AppBaseUrl.TrimEnd('/')}/confirm-email?userId={token.UserId}&token={Uri.EscapeDataString(token.Token)}");

        await sender.SendAsync(Templates.ConfirmEmail(token.Email, link), cancellationToken);
    }
}
