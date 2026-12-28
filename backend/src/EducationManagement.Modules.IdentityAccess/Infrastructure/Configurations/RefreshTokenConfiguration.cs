using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure.Configurations;

/// <summary>Maps <see cref="RefreshToken"/> to the approved <c>refresh_tokens</c> table.</summary>
public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", table =>
        {
            table.HasCheckConstraint("ck_refresh_tokens_expiry", "expires_at_utc > issued_at_utc");
            table.HasCheckConstraint(
                "ck_refresh_tokens_revoked",
                "revoked_at_utc IS NULL OR revoked_reason IS NOT NULL");
            table.HasCheckConstraint(
                "ck_refresh_tokens_revoked_reason",
                "revoked_reason IS NULL OR revoked_reason IN ('Logout','PasswordChanged','ReuseDetected','MembershipRevoked','AdminRevoked')");
        });

        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        builder.Property(token => token.UserId).HasColumnName("user_id");
        builder.Property(token => token.TokenHash).HasColumnName("token_hash").IsRequired();
        builder.Property(token => token.FamilyId).HasColumnName("family_id");
        builder.Property(token => token.IssuedAtUtc).HasColumnName("issued_at_utc").HasDefaultValueSql("now()");
        builder.Property(token => token.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(token => token.RevokedAtUtc).HasColumnName("revoked_at_utc");
        builder.Property(token => token.ReplacedByTokenId).HasColumnName("replaced_by_token_id");
        builder.Property(token => token.RevokedReason).HasColumnName("revoked_reason");
        builder.Property(token => token.CreatedByIp).HasColumnName("created_by_ip").HasColumnType("inet");
        builder.Property(token => token.UserAgent).HasColumnName("user_agent");

        builder.HasOne(token => token.User)
            .WithMany(user => user.RefreshTokens)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_refresh_tokens_user");

        builder.HasOne(token => token.ReplacedByToken)
            .WithMany()
            .HasForeignKey(token => token.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_refresh_tokens_replaced_by");

        builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("uq_refresh_tokens_hash");
        builder.HasIndex(token => new { token.UserId, token.FamilyId })
            .HasDatabaseName("ix_refresh_tokens_user_family");
        builder.HasIndex(token => token.ExpiresAtUtc).HasDatabaseName("ix_refresh_tokens_expiry");
    }
}
