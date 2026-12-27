using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure.Configurations;

/// <summary>Maps <see cref="User"/> to the approved <c>users</c> table.</summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasCheckConstraint("ck_users_contact", "email IS NOT NULL OR phone IS NOT NULL");
            table.HasCheckConstraint("ck_users_email_pair", "(email IS NULL) = (normalized_email IS NULL)");
            table.HasCheckConstraint("ck_users_phone_pair", "(phone IS NULL) = (normalized_phone IS NULL)");
        });

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(320);
        builder.Property(user => user.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(320);
        builder.Property(user => user.Phone).HasColumnName("phone").HasMaxLength(32);
        builder.Property(user => user.NormalizedPhone).HasColumnName("normalized_phone").HasMaxLength(32);
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
        builder.Property(user => user.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(user => user.TwoFactorEnabled).HasColumnName("two_factor_enabled").HasDefaultValue(false);
        builder.Property(user => user.LastLoginAtUtc).HasColumnName("last_login_at_utc");
        builder.Property(user => user.CreatedAtUtc).HasColumnName("created_at_utc").HasDefaultValueSql("now()");
        builder.Property(user => user.UpdatedAtUtc).HasColumnName("updated_at_utc").HasDefaultValueSql("now()");
        builder.Property<uint>("xmin").HasColumnName("xmin").IsRowVersion();

        builder.HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("normalized_email IS NOT NULL")
            .HasDatabaseName("uq_users_normalized_email");
        builder.HasIndex(user => user.NormalizedPhone)
            .IsUnique()
            .HasFilter("normalized_phone IS NOT NULL")
            .HasDatabaseName("uq_users_normalized_phone");
    }
}
