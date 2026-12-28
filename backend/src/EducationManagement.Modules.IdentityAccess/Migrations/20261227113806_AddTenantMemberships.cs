using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationManagement.Modules.IdentityAccess.Migrations;

/// <inheritdoc />
public partial class AddTenantMemberships : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tenant_memberships",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                membership_type = table.Column<string>(type: "text", nullable: false),
                status = table.Column<string>(type: "text", nullable: false, defaultValue: "Active"),
                joined_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenant_memberships", x => x.id);
                table.CheckConstraint("ck_tenant_memberships_revoked", "(status = 'Active' AND revoked_at_utc IS NULL) OR (status = 'Revoked' AND revoked_at_utc IS NOT NULL)");
                table.CheckConstraint("ck_tenant_memberships_status", "status IN ('Active','Revoked')");
                table.CheckConstraint("ck_tenant_memberships_type", "membership_type IN ('Owner','Assistant')");
                table.ForeignKey(
                    name: "fk_tenant_memberships_user",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_tenant_memberships_tenant_status",
            table: "tenant_memberships",
            columns: new[] { "tenant_id", "status" });

        migrationBuilder.CreateIndex(
            name: "ix_tenant_memberships_user_status",
            table: "tenant_memberships",
            columns: new[] { "user_id", "status" });

        migrationBuilder.CreateIndex(
            name: "uq_tenant_memberships_active_owner",
            table: "tenant_memberships",
            column: "tenant_id",
            unique: true,
            filter: "membership_type = 'Owner' AND status = 'Active'");

        migrationBuilder.CreateIndex(
            name: "uq_tenant_memberships_active_user",
            table: "tenant_memberships",
            column: "user_id",
            unique: true,
            filter: "status = 'Active'");

        migrationBuilder.CreateIndex(
            name: "uq_tenant_memberships_tenant_id",
            table: "tenant_memberships",
            columns: new[] { "tenant_id", "id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_tenant_memberships_tenant_user",
            table: "tenant_memberships",
            columns: new[] { "tenant_id", "user_id" },
            unique: true);

        // Approved cross-module FK (MODULE-OWNERSHIP-MAP §4): tenants is created by the staged
        // Tenant Workspace migration that the deployment runner applies before this one.
        migrationBuilder.AddForeignKey(
            name: "fk_tenant_memberships_tenant",
            table: "tenant_memberships",
            column: "tenant_id",
            principalTable: "tenants",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_tenant_memberships_tenant",
            table: "tenant_memberships");

        migrationBuilder.DropTable(
            name: "tenant_memberships");
    }
}
