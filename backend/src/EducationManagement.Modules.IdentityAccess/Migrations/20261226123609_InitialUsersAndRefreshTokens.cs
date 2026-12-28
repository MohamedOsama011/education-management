using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationManagement.Modules.IdentityAccess.Migrations;

/// <inheritdoc />
public partial class InitialUsersAndRefreshTokens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                normalized_email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                normalized_phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                password_hash = table.Column<string>(type: "text", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                last_login_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
                table.CheckConstraint("ck_users_contact", "email IS NOT NULL OR phone IS NOT NULL");
                table.CheckConstraint("ck_users_email_pair", "(email IS NULL) = (normalized_email IS NULL)");
                table.CheckConstraint("ck_users_phone_pair", "(phone IS NULL) = (normalized_phone IS NULL)");
            });

        migrationBuilder.CreateTable(
            name: "refresh_tokens",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                token_hash = table.Column<string>(type: "text", nullable: false),
                family_id = table.Column<Guid>(type: "uuid", nullable: false),
                issued_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                replaced_by_token_id = table.Column<Guid>(type: "uuid", nullable: true),
                revoked_reason = table.Column<string>(type: "text", nullable: true),
                created_by_ip = table.Column<IPAddress>(type: "inet", nullable: true),
                user_agent = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_refresh_tokens", x => x.id);
                table.CheckConstraint("ck_refresh_tokens_expiry", "expires_at_utc > issued_at_utc");
                table.CheckConstraint("ck_refresh_tokens_revoked", "revoked_at_utc IS NULL OR revoked_reason IS NOT NULL");
                table.CheckConstraint("ck_refresh_tokens_revoked_reason", "revoked_reason IS NULL OR revoked_reason IN ('Logout','PasswordChanged','ReuseDetected','MembershipRevoked','AdminRevoked')");
                table.ForeignKey(
                    name: "fk_refresh_tokens_replaced_by",
                    column: x => x.replaced_by_token_id,
                    principalTable: "refresh_tokens",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_refresh_tokens_user",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_expiry",
            table: "refresh_tokens",
            column: "expires_at_utc");

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_replaced_by_token_id",
            table: "refresh_tokens",
            column: "replaced_by_token_id");

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_user_family",
            table: "refresh_tokens",
            columns: new[] { "user_id", "family_id" });

        migrationBuilder.CreateIndex(
            name: "uq_refresh_tokens_hash",
            table: "refresh_tokens",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_users_normalized_email",
            table: "users",
            column: "normalized_email",
            unique: true,
            filter: "normalized_email IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "uq_users_normalized_phone",
            table: "users",
            column: "normalized_phone",
            unique: true,
            filter: "normalized_phone IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "refresh_tokens");

        migrationBuilder.DropTable(
            name: "users");
    }
}
