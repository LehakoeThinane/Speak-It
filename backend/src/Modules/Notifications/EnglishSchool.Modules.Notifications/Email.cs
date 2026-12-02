using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text;

namespace EnglishSchool.Modules.Notifications;

/// <summary>Bound from <c>Email</c>.</summary>
public sealed class EmailOptions
{
    public const string Section = "Email";

    [Required]
    public string SmtpHost { get; set; } = "localhost";

    [Range(1, 65535)]
    public int SmtpPort { get; set; } = 1025;

    public bool EnableSsl { get; set; }

    [Required]
    [EmailAddress]
    public string FromAddress { get; set; } = "no-reply@englishschool.local";

    [Required]
    public string FromName { get; set; } = "EnglishSchool";

    /// <summary>Base URL of the web app, used to build links in emails (no trailing slash).</summary>
    [Required]
    [Url]
    public string AppBaseUrl { get; set; } = "http://localhost:5173";
}

/// <summary>An email ready to send.</summary>
public sealed record EmailMessage(string To, string Subject, string TextBody, string HtmlBody);

/// <summary>Sends email. SMTP in Stage 1a (Mailpit locally); the production provider is chosen later.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

internal sealed class SmtpEmailSender(Microsoft.Extensions.Options.IOptions<EmailOptions> options) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        using var mail = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = message.Subject,
            Body = message.TextBody,
            IsBodyHtml = false,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8,
        };
        mail.To.Add(message.To);
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.HtmlBody, Encoding.UTF8, "text/html"));

        using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort) { EnableSsl = settings.EnableSsl };
        await client.SendMailAsync(mail, cancellationToken);
    }
}
