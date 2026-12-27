using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure.Configurations;

/// <summary>Maps <see cref="TenantMembership"/> to the approved <c>tenant_memberships</c> table.</summary>
public sealed class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembership>
{
    public void Configure(EntityTypeBuilder<TenantMembership> builder)
    {
        builder.ToTable("tenant_memberships", table =>
        {
            table.HasCheckConstraint(
                "ck_tenant_memberships_revoked",
                "(status = 'Active' AND revoked_at_utc IS NULL) OR (status = 'Revoked' AND revoked_at_utc IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_tenant_memberships_type",
                "membership_type IN ('Owner','Assistant')");
            table.HasCheckConstraint(
                "ck_tenant_memberships_status",
                "status IN ('Active','Revoked')");
        });

        builder.HasKey(membership => membership.Id);
        builder.Property(membership => membership.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        builder.Property(membership => membership.TenantId).HasColumnName("tenant_id");
        builder.Property(membership => membership.UserId).HasColumnName("user_id");
        builder.Property(membership => membership.MembershipType).HasColumnName("membership_type").IsRequired();
        builder.Property(membership => membership.Status).HasColumnName("status").HasDefaultValue(MembershipStatuses.Active);
        builder.Property(membership => membership.JoinedAtUtc).HasColumnName("joined_at_utc").HasDefaultValueSql("now()");
        builder.Property(membership => membership.RevokedAtUtc).HasColumnName("revoked_at_utc");
        builder.Property(membership => membership.CreatedAtUtc).HasColumnName("created_at_utc").HasDefaultValueSql("now()");
        builder.Property(membership => membership.UpdatedAtUtc).HasColumnName("updated_at_utc").HasDefaultValueSql("now()");
        builder.Property<uint>("xmin").HasColumnName("xmin").IsRowVersion();

        // tenant_id -> tenants.id is an approved cross-module database FK added by the staged
        // migration (no code navigation across the module boundary).
        builder.HasOne(membership => membership.User)
            .WithMany(user => user.Memberships)
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tenant_memberships_user");

        builder.HasIndex(membership => new { membership.TenantId, membership.UserId })
            .IsUnique()
            .HasDatabaseName("uq_tenant_memberships_tenant_user");
        builder.HasIndex(membership => membership.UserId)
            .IsUnique()
            .HasFilter("status = 'Active'")
            .HasDatabaseName("uq_tenant_memberships_active_user");
        builder.HasIndex(membership => membership.TenantId)
            .IsUnique()
            .HasFilter("membership_type = 'Owner' AND status = 'Active'")
            .HasDatabaseName("uq_tenant_memberships_active_owner");
        builder.HasIndex(membership => new { membership.TenantId, membership.Id })
            .IsUnique()
            .HasDatabaseName("uq_tenant_memberships_tenant_id");
        builder.HasIndex(membership => new { membership.TenantId, membership.Status })
            .HasDatabaseName("ix_tenant_memberships_tenant_status");
        builder.HasIndex(membership => new { membership.UserId, membership.Status })
            .HasDatabaseName("ix_tenant_memberships_user_status");
    }
}
