using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>
/// Delivers every module's outbox. Wakes as soon as a commit signals new messages, and otherwise polls every
/// <see cref="OutboxOptions.PollInterval"/> as a safety net (missed signals, other instances, retries due).
/// </summary>
public sealed partial class OutboxProcessor(
    IEnumerable<IModuleOutbox> outboxes,
    OutboxSignal signal,
    IOptions<OutboxOptions> options,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    private readonly IReadOnlyList<IModuleOutbox> _outboxes = outboxes.ToList();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);
            await signal.WaitAsync(options.Value.PollInterval, stoppingToken);
        }
    }

    /// <summary>Drains every outbox: keeps taking full batches until one comes back short.</summary>
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        foreach (var outbox in _outboxes)
        {
            try
            {
                int claimed;
                do
                {
                    claimed = await outbox.ProcessBatchAsync(cancellationToken);
                }
                while (claimed >= options.Value.BatchSize && !cancellationToken.IsCancellationRequested);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // A database blip must not kill the processor; the next poll retries.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogOutboxFailed(logger, ex, outbox.Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Processing the {Outbox} outbox failed; retrying on the next poll")]
    private static partial void LogOutboxFailed(ILogger logger, Exception exception, string outbox);
}
