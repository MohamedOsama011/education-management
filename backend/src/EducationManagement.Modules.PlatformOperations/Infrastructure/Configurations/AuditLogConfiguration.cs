using EducationManagement.Modules.PlatformOperations.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure.Configurations;

/// <summary>Maps <see cref="AuditLog"/> to the approved <c>audit_logs</c> table.</summary>
public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        // Append-only is enforced by the trg_audit_logs_no_update trigger added in the migration;
        // cross-module references (tenant/user/membership) are approved database FKs added there too.
        builder.ToTable("audit_logs", table =>
        {
            table.HasCheckConstraint(
                "ck_audit_logs_actor",
                "actor_user_id IS NOT NULL OR actor_membership_id IS NOT NULL OR platform_admin_user_id IS NOT NULL");
        });

        builder.HasKey(audit => audit.Id);
        builder.Property(audit => audit.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        builder.Property(audit => audit.TenantId).HasColumnName("tenant_id");
        builder.Property(audit => audit.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(audit => audit.ActorMembershipId).HasColumnName("actor_membership_id");
        builder.Property(audit => audit.PlatformAdminUserId).HasColumnName("platform_admin_user_id");
        builder.Property(audit => audit.Action).HasColumnName("action").IsRequired();
        builder.Property(audit => audit.EntityType).HasColumnName("entity_type").IsRequired();
        builder.Property(audit => audit.EntityId).HasColumnName("entity_id");
        builder.Property(audit => audit.BeforeJson).HasColumnName("before_json").HasColumnType("jsonb");
        builder.Property(audit => audit.AfterJson).HasColumnName("after_json").HasColumnType("jsonb");
        builder.Property(audit => audit.Reason).HasColumnName("reason");
        builder.Property(audit => audit.OccurredAtUtc).HasColumnName("occurred_at_utc").HasDefaultValueSql("now()");
        builder.Property(audit => audit.CorrelationId).HasColumnName("correlation_id");
        builder.Property(audit => audit.ClientIp).HasColumnName("client_ip").HasColumnType("inet");

        builder.HasIndex(audit => new { audit.TenantId, audit.OccurredAtUtc })
            .HasDatabaseName("ix_audit_logs_tenant_occurred");
        builder.HasIndex(audit => new { audit.EntityType, audit.EntityId })
            .HasDatabaseName("ix_audit_logs_entity");
        builder.HasIndex(audit => audit.CorrelationId).HasDatabaseName("ix_audit_logs_correlation");
    }
}
