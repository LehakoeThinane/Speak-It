using System.Collections.Concurrent;
using EnglishSchool.Modules.Notifications;

namespace EnglishSchool.IntegrationTests.Infrastructure;

/// <summary>Replaces SMTP in tests: keeps every email so tests can wait for and read them.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent.ToArray();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> To(string address) =>
        _sent.Where(m => string.Equals(m.To, address, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Waits until an email to <paramref name="address"/> matching <paramref name="match"/> arrives (outbox is async).</summary>
    public async Task<EmailMessage> WaitForAsync(string address, Func<EmailMessage, bool>? match = null, int timeoutSeconds = 10)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < deadline)
        {
            var found = To(address).FirstOrDefault(m => match?.Invoke(m) ?? true);
            if (found is not null)
            {
                return found;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No matching email to {address} within {timeoutSeconds}s.");
    }

    /// <summary>Asserts no email to <paramref name="address"/> arrives within a short grace period.</summary>
    public async Task ShouldReceiveNothingAsync(string address, int graceMilliseconds = 2500)
    {
        await Task.Delay(graceMilliseconds);
        To(address).ShouldBeEmpty();
    }
}
