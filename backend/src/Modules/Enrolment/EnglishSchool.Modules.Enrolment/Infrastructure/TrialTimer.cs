using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Modules.Enrolment.Infrastructure;

/// <summary>
/// The scheduled timer behind trials (CLAUDE.md: access changes only by payment webhooks or timers). Every run it
/// sends "ending soon" once per trial and ends trials whose time is up. Each enrolment is saved on its own, so one
/// conflict (for example a payment arriving at the same moment in Stage 4) never blocks the rest; a skipped one is
/// picked up on the next run.
/// </summary>
internal sealed partial class TrialTimer(
    EnrolmentModuleDbContext db,
    TimeProvider timeProvider,
    IOptions<EnrolmentOptions> options,
    ILogger<TrialTimer> logger)
{
    public const string JobId = "enrolment-trial-timer";

    private const int BatchSize = 200;

    [AutomaticRetry(Attempts = 0)] // it runs again on its schedule
    [DisableConcurrentExecution(timeoutInSeconds: 120)]
    public async Task<TrialTimerResult> RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var notice = TimeSpan.FromDays(options.Value.TrialEndingNoticeDays);

        var noticed = await ProcessAsync(
            e => e.Status == Domain.EnrolmentStatus.Trial && e.EndingNoticeSentAt == null
                && e.TrialEndsAt > now && e.TrialEndsAt <= now + notice,
            e => e.NoteEndingSoon(now, notice),
            cancellationToken);

        var ended = await ProcessAsync(
            e => e.Status == Domain.EnrolmentStatus.Trial && e.TrialEndsAt <= now,
            e => e.EndTrialIfDue(now),
            cancellationToken);

        if (noticed + ended > 0)
        {
            LogRun(logger, noticed, ended);
        }

        return new TrialTimerResult(noticed, ended);
    }

    private async Task<int> ProcessAsync(
        System.Linq.Expressions.Expression<Func<Domain.Enrolment, bool>> due,
        Func<Domain.Enrolment, bool> apply,
        CancellationToken cancellationToken)
    {
        // Timers run outside any request, so they see every account (the filter would otherwise hide everything).
        var batch = await db.Enrolments.IgnoreQueryFilters().Where(due).OrderBy(e => e.TrialEndsAt)
            .Take(BatchSize).ToListAsync(cancellationToken);

        var changed = 0;
        foreach (var enrolment in batch)
        {
            if (!apply(enrolment))
            {
                continue;
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                changed++;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.Entry(enrolment).State = EntityState.Detached; // changed elsewhere; the next run looks again
            }
        }

        return changed;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Trial timer: {Noticed} ending-soon notices, {Ended} trials ended")]
    private static partial void LogRun(ILogger logger, int noticed, int ended);
}

internal sealed record TrialTimerResult(int Noticed, int Ended);

/// <summary>
/// Registers the trial timer once the database is reachable. Runs in the background and retries, so the app still
/// starts (and reports "unhealthy" on readiness) while PostgreSQL is down.
/// </summary>
internal sealed partial class EnrolmentRecurringJobs(IRecurringJobManager jobs, ILogger<EnrolmentRecurringJobs> logger)
    : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                jobs.AddOrUpdate<TrialTimer>(TrialTimer.JobId, t => t.RunAsync(CancellationToken.None), "*/15 * * * *");
                return;
            }
#pragma warning disable CA1031 // any failure here (usually no database yet) is retried, never fatal
            catch (Exception e)
#pragma warning restore CA1031
            {
                LogRetry(logger, e);
            }

            await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not register the enrolment recurring jobs yet; retrying")]
    private static partial void LogRetry(ILogger logger, Exception exception);
}
