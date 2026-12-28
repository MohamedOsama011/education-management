using EducationManagement.Modules.PlatformOperations.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.PlatformOperations.Infrastructure.Configurations;

/// <summary>Maps <see cref="Plan"/> to the approved <c>plans</c> table.</summary>
public sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable("plans", table =>
        {
            table.HasCheckConstraint("ck_plans_price", "monthly_price >= 0");
            table.HasCheckConstraint("ck_plans_trial", "trial_days >= 0");
            table.HasCheckConstraint("ck_plans_grace", "grace_days >= 0");
        });

        builder.HasKey(plan => plan.Id);
        builder.Property(plan => plan.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        builder.Property(plan => plan.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        builder.Property(plan => plan.Name).HasColumnName("name").IsRequired();
        builder.Property(plan => plan.MonthlyPrice).HasColumnName("monthly_price").HasPrecision(12, 2);
        builder.Property(plan => plan.Currency).HasColumnName("currency").HasMaxLength(3).HasDefaultValue("EGP");
        builder.Property(plan => plan.TrialDays).HasColumnName("trial_days").HasDefaultValue(14);
        builder.Property(plan => plan.GraceDays).HasColumnName("grace_days").HasDefaultValue(7);
        builder.Property(plan => plan.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(plan => plan.CreatedAtUtc).HasColumnName("created_at_utc").HasDefaultValueSql("now()");
        builder.Property(plan => plan.UpdatedAtUtc).HasColumnName("updated_at_utc").HasDefaultValueSql("now()");

        builder.HasIndex(plan => plan.Code).IsUnique().HasDatabaseName("uq_plans_code");
    }
}
