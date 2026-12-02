using System.ComponentModel.DataAnnotations;

namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>Bound from <c>Outbox</c>. Defaults follow ADR 0006.</summary>
public sealed class OutboxOptions
{
    public const string Section = "Outbox";

    /// <summary>Safety-net poll interval when no signal arrives.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);

    [Range(1, 500)]
    public int BatchSize { get; set; } = 20;

    /// <summary>After this many failed attempts a message is left for an operator.</summary>
    [Range(1, 100)]
    public int MaxAttempts { get; set; } = 10;

    public TimeSpan MaxBackoff { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How long a claimed batch is reserved for one processor. Must exceed the slowest handler.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Delay before the next attempt: 2^attempts seconds, capped at <see cref="MaxBackoff"/>.</summary>
    public TimeSpan BackoffFor(int attempts)
    {
        var seconds = Math.Pow(2, Math.Clamp(attempts, 0, 30));
        return TimeSpan.FromSeconds(Math.Min(seconds, MaxBackoff.TotalSeconds));
    }
}
