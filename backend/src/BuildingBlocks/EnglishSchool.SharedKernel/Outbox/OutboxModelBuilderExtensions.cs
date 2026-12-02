using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.SharedKernel.Outbox;

public static class OutboxModelBuilderExtensions
{
    internal const string MessagesTable = "outbox_messages";
    internal const string ConsumersTable = "outbox_consumers";

    /// <summary>
    /// Maps the outbox tables into the context's default schema. Column names are explicit, so the delivery query
    /// works whatever naming convention the module uses.
    /// </summary>
    public static ModelBuilder AddOutbox(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable(MessagesTable);
            b.HasKey(m => m.Id).HasName("pk_outbox_messages");
            b.Property(m => m.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(m => m.Type).HasColumnName("type").HasMaxLength(500);
            b.Property(m => m.Payload).HasColumnName("payload").HasColumnType("jsonb");
            b.Property(m => m.OccurredAt).HasColumnName("occurred_at");
            b.Property(m => m.ProcessedAt).HasColumnName("processed_at");
            b.Property(m => m.Attempts).HasColumnName("attempts");
            b.Property(m => m.LastError).HasColumnName("last_error").HasMaxLength(4000);
            b.Property(m => m.NextAttemptAt).HasColumnName("next_attempt_at");
            b.Property(m => m.LockedUntil).HasColumnName("locked_until");
            b.HasIndex(m => new { m.NextAttemptAt, m.OccurredAt })
                .HasDatabaseName("ix_outbox_messages_pending")
                .HasFilter("processed_at IS NULL");
        });

        modelBuilder.Entity<OutboxConsumer>(b =>
        {
            b.ToTable(ConsumersTable);
            b.HasKey(c => new { c.MessageId, c.HandlerName }).HasName("pk_outbox_consumers");
            b.Property(c => c.MessageId).HasColumnName("message_id");
            b.Property(c => c.HandlerName).HasColumnName("handler_name").HasMaxLength(500);
            b.Property(c => c.ProcessedAt).HasColumnName("processed_at");
        });

        return modelBuilder;
    }
}
