using System.Text.Json;

namespace EnglishSchool.SharedKernel.Audit;

/// <summary>
/// One staff action, recorded in the module's own <c>audit_log</c> table in the same transaction as the change.
/// Append-only: the table has a trigger that rejects UPDATE and DELETE (see <see cref="AuditMigrationExtensions"/>).
/// Details hold IDs and changed field names or values, never passwords, tokens or children's personal data.
/// </summary>
public sealed class AuditEntry
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private AuditEntry()
    {
    }

    public Guid Id { get; private init; }

    /// <summary>The user who did it; null for system actions (jobs, CLI).</summary>
    public Guid? ActorUserId { get; private init; }

    /// <summary>Stable dotted name, e.g. <c>staff.invited</c>, <c>catalogue.version_published</c>.</summary>
    public string Action { get; private init; } = string.Empty;

    public string TargetType { get; private init; } = string.Empty;

    public Guid TargetId { get; private init; }

    /// <summary>Small JSON object with the facts of the action.</summary>
    public string Details { get; private init; } = "{}";

    public DateTimeOffset OccurredAt { get; private init; }

    public static AuditEntry Create(
        Guid? actorUserId,
        string action,
        string targetType,
        Guid targetId,
        object? details,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetType);

        return new AuditEntry
        {
            Id = Guid.CreateVersion7(),
            ActorUserId = actorUserId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Details = details is null ? "{}" : JsonSerializer.Serialize(details, Json),
            OccurredAt = now,
        };
    }
}
