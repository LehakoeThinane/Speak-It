namespace EnglishSchool.Modules.Enrolment.Domain;

/// <summary>Whether a learner may open an item right now.</summary>
public enum AccessKind
{
    /// <summary>Open through the learner's enrolment.</summary>
    Open,

    /// <summary>A free-preview item: open to any signed-in user, enrolled or not (D4).</summary>
    Preview,

    /// <summary>Not open; <see cref="ItemAccessState.Reason"/> says why.</summary>
    Locked,
}

/// <summary>Why an item is locked. The UI explains each one.</summary>
public enum LockReason
{
    None,

    /// <summary>The learner has no enrolment on this version.</summary>
    NotEnrolled,

    /// <summary>The enrolment exists but its access has ended (for example the trial ran out).</summary>
    AccessEnded,

    /// <summary>"After the previous item": the item before isn't completed yet.</summary>
    PreviousNotCompleted,

    /// <summary>"After n days": it opens at <see cref="ItemAccessState.OpensAt"/>.</summary>
    NotYet,
}

/// <summary>What a learner may do with one lesson item, and why not.</summary>
/// <param name="ItemId">The lesson item.</param>
/// <param name="Kind">Open, free preview or locked.</param>
/// <param name="Reason">Why it is locked, or <see cref="LockReason.None"/>.</param>
/// <param name="OpensAt">When a time-locked item opens.</param>
/// <param name="DueAt">Suggested deadline (D5), if the item has one and the learner is enrolled.</param>
public sealed record ItemAccessState(
    Guid ItemId,
    AccessKind Kind,
    LockReason Reason,
    DateTimeOffset? OpensAt,
    DateTimeOffset? DueAt)
{
    public bool CanOpen => Kind != AccessKind.Locked;
}

/// <summary>
/// What Enrolment needs to know about one item of the outline, in course order (position counts through every
/// module, so "after the previous item" crosses week boundaries).
/// </summary>
public sealed record OutlineItem(Guid Id, int Position, bool IsFreePreview, string UnlockKind, int? UnlockDays, int? DueOffsetDays);

/// <summary>
/// The unlock rules (Stage 2 plan D6, evaluated here per Stage 3 plan D4). Pure, so every rule is unit tested:
/// the enrolment, outline, completed items and time are all passed in.
/// </summary>
public static class ItemAccess
{
    public static IReadOnlyList<ItemAccessState> Evaluate(
        Enrolment? enrolment,
        IReadOnlyList<OutlineItem> outline,
        IReadOnlySet<Guid> completedItemIds,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(completedItemIds);

        var ordered = outline.OrderBy(i => i.Position).ToList();
        var result = new List<ItemAccessState>(ordered.Count);
        for (var index = 0; index < ordered.Count; index++)
        {
            var previous = index == 0 ? null : ordered[index - 1];
            result.Add(EvaluateOne(enrolment, ordered[index], previous, completedItemIds, now));
        }

        return result;
    }

    private static ItemAccessState EvaluateOne(
        Enrolment? enrolment, OutlineItem item, OutlineItem? previous, IReadOnlySet<Guid> completed, DateTimeOffset now)
    {
        var due = enrolment?.DueAt(item.DueOffsetDays);

        // Free previews ignore unlock rules and need no enrolment (Stage 2 plan D6).
        if (item.IsFreePreview)
        {
            return new(item.Id, AccessKind.Preview, LockReason.None, null, due);
        }

        if (enrolment is null)
        {
            return new(item.Id, AccessKind.Locked, LockReason.NotEnrolled, null, null);
        }

        if (!enrolment.HasAccess(now))
        {
            return new(item.Id, AccessKind.Locked, LockReason.AccessEnded, null, due);
        }

        switch (item.UnlockKind)
        {
            case "AfterPrevious" when previous is not null && !completed.Contains(previous.Id):
                return new(item.Id, AccessKind.Locked, LockReason.PreviousNotCompleted, null, due);

            case "AfterDays" when item.UnlockDays is { } days:
                var opens = enrolment.EnrolledAt.AddDays(days);
                return now < opens
                    ? new(item.Id, AccessKind.Locked, LockReason.NotYet, opens, due)
                    : new(item.Id, AccessKind.Open, LockReason.None, opens, due);

            default:
                return new(item.Id, AccessKind.Open, LockReason.None, null, due);
        }
    }
}
