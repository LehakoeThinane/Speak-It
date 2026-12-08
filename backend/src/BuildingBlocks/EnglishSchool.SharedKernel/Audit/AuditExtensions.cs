using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EnglishSchool.SharedKernel.Audit;

public static class AuditModelBuilderExtensions
{
    internal const string Table = "audit_log";

    /// <summary>Maps <see cref="AuditEntry"/> to <c>audit_log</c> in the context's default schema.</summary>
    public static ModelBuilder AddAuditLog(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<AuditEntry>(b =>
        {
            b.ToTable(Table);
            b.HasKey(e => e.Id).HasName("pk_audit_log");
            b.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(e => e.ActorUserId).HasColumnName("actor_user_id");
            b.Property(e => e.Action).HasColumnName("action").HasMaxLength(100);
            b.Property(e => e.TargetType).HasColumnName("target_type").HasMaxLength(100);
            b.Property(e => e.TargetId).HasColumnName("target_id");
            b.Property(e => e.Details).HasColumnName("details").HasColumnType("jsonb");
            b.Property(e => e.OccurredAt).HasColumnName("occurred_at");
            b.HasIndex(e => new { e.TargetType, e.TargetId }).HasDatabaseName("ix_audit_log_target");
            b.HasIndex(e => e.OccurredAt).HasDatabaseName("ix_audit_log_occurred_at");
        });

        return modelBuilder;
    }
}

public static class AuditMigrationExtensions
{
    /// <summary>
    /// Makes <c>{schema}.audit_log</c> append-only: a trigger raises an error on any UPDATE or DELETE, whoever
    /// runs it. Call from the migration that creates the table.
    /// </summary>
    public static void MakeAuditLogAppendOnly(this MigrationBuilder migrationBuilder, string schema)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);

        migrationBuilder.Sql($"""
            CREATE OR REPLACE FUNCTION "{schema}".audit_log_append_only() RETURNS trigger
            LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'audit_log is append-only';
            END;
            $$;

            CREATE TRIGGER audit_log_append_only
                BEFORE UPDATE OR DELETE ON "{schema}".{AuditModelBuilderExtensions.Table}
                FOR EACH ROW EXECUTE FUNCTION "{schema}".audit_log_append_only();
            """);
    }

    public static void DropAuditLogAppendOnly(this MigrationBuilder migrationBuilder, string schema)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql($"""
            DROP TRIGGER IF EXISTS audit_log_append_only ON "{schema}".{AuditModelBuilderExtensions.Table};
            DROP FUNCTION IF EXISTS "{schema}".audit_log_append_only();
            """);
    }
}
