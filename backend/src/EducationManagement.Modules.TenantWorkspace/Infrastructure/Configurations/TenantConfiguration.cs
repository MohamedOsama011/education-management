using EducationManagement.Modules.TenantWorkspace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.TenantWorkspace.Infrastructure.Configurations;

/// <summary>Maps <see cref="Tenant"/> to the approved <c>tenants</c> table.</summary>
public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants", table =>
        {
            table.HasCheckConstraint("ck_tenants_grace", "default_late_grace_minutes >= 0");
            table.HasCheckConstraint(
                "ck_tenants_access_state",
                "access_state IN ('Full','ReadOnly','Suspended')");
        });

        builder.HasKey(tenant => tenant.Id);
        builder.Property(tenant => tenant.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        // owner_user_id -> users.id is an approved cross-module database FK added by the staged
        // migration (Identity & Access users table exists first); no code navigation is added.
        builder.Property(tenant => tenant.OwnerUserId).HasColumnName("owner_user_id");
        builder.Property(tenant => tenant.Name).HasColumnName("name").IsRequired();
        builder.Property(tenant => tenant.TimeZoneId).HasColumnName("time_zone_id").HasDefaultValue("Africa/Cairo");
        builder.Property(tenant => tenant.DefaultLateGraceMinutes)
            .HasColumnName("default_late_grace_minutes")
            .HasDefaultValue(0);
        builder.Property(tenant => tenant.AccessState).HasColumnName("access_state").HasDefaultValue(TenantAccessStates.Full);
        builder.Property(tenant => tenant.AccessStateChangedAtUtc).HasColumnName("access_state_changed_at_utc");
        builder.Property(tenant => tenant.CreatedAtUtc).HasColumnName("created_at_utc").HasDefaultValueSql("now()");
        builder.Property(tenant => tenant.UpdatedAtUtc).HasColumnName("updated_at_utc").HasDefaultValueSql("now()");
        builder.Property<uint>("xmin").HasColumnName("xmin").IsRowVersion();

        builder.HasIndex(tenant => tenant.OwnerUserId).IsUnique().HasDatabaseName("uq_tenants_owner");
        builder.HasIndex(tenant => tenant.AccessState).HasDatabaseName("ix_tenants_access_state");
    }
}
