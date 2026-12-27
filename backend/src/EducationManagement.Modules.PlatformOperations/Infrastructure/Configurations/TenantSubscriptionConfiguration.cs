using EducationManagement.Modules.PlatformOperations.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure.Configurations;

/// <summary>Maps <see cref="TenantSubscription"/> to the approved <c>tenant_subscriptions</c> table.</summary>
public sealed class TenantSubscriptionConfiguration : IEntityTypeConfiguration<TenantSubscription>
{
    public void Configure(EntityTypeBuilder<TenantSubscription> builder)
    {
        builder.ToTable("tenant_subscriptions", table =>
        {
            table.HasCheckConstraint(
                "ck_tenant_subscriptions_status",
                "status IN ('Trial','Active','GracePeriod','ReadOnly')");
            table.HasCheckConstraint(
                "ck_tenant_subscriptions_trial",
                "trial_ends_at_utc > trial_starts_at_utc");
            table.HasCheckConstraint(
                "ck_tenant_subscriptions_period",
                "(current_period_starts_at_utc IS NULL) = (current_period_ends_at_utc IS NULL)");
            table.HasCheckConstraint(
                "ck_tenant_subscriptions_period_order",
                "current_period_starts_at_utc IS NULL OR current_period_ends_at_utc > current_period_starts_at_utc");
            table.HasCheckConstraint(
                "ck_tenant_subscriptions_grace",
                "grace_ends_at_utc IS NULL OR current_period_ends_at_utc IS NULL OR grace_ends_at_utc > current_period_ends_at_utc");
        });

        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        // tenant_id -> tenants.id is an approved cross-module database FK added by the staged
        // migration; no code navigation across the module boundary.
        builder.Property(subscription => subscription.TenantId).HasColumnName("tenant_id");
        builder.Property(subscription => subscription.PlanId).HasColumnName("plan_id");
        builder.Property(subscription => subscription.Status).HasColumnName("status").HasDefaultValue(SubscriptionStatuses.Trial);
        builder.Property(subscription => subscription.TrialStartsAtUtc).HasColumnName("trial_starts_at_utc");
        builder.Property(subscription => subscription.TrialEndsAtUtc).HasColumnName("trial_ends_at_utc");
        builder.Property(subscription => subscription.CurrentPeriodStartsAtUtc).HasColumnName("current_period_starts_at_utc");
        builder.Property(subscription => subscription.CurrentPeriodEndsAtUtc).HasColumnName("current_period_ends_at_utc");
        builder.Property(subscription => subscription.GraceEndsAtUtc).HasColumnName("grace_ends_at_utc");
        builder.Property(subscription => subscription.CreatedAtUtc).HasColumnName("created_at_utc").HasDefaultValueSql("now()");
        builder.Property(subscription => subscription.UpdatedAtUtc).HasColumnName("updated_at_utc").HasDefaultValueSql("now()");
        builder.Property<uint>("xmin").HasColumnName("xmin").IsRowVersion();

        builder.HasOne(subscription => subscription.Plan)
            .WithMany()
            .HasForeignKey(subscription => subscription.PlanId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tenant_subscriptions_plan");

        builder.HasIndex(subscription => subscription.TenantId)
            .IsUnique()
            .HasDatabaseName("uq_tenant_subscriptions_tenant");
        builder.HasIndex(subscription => new { subscription.TenantId, subscription.Id })
            .IsUnique()
            .HasDatabaseName("uq_tenant_subscriptions_tenant_id");
    }
}
