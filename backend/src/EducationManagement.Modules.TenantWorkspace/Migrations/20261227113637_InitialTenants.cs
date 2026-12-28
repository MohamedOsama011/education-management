using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationManagement.Modules.TenantWorkspace.Migrations;

/// <inheritdoc />
public partial class InitialTenants : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tenants",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                owner_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                time_zone_id = table.Column<string>(type: "text", nullable: false, defaultValue: "Africa/Cairo"),
                default_late_grace_minutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                access_state = table.Column<string>(type: "text", nullable: false, defaultValue: "Full"),
                access_state_changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenants", x => x.id);
                table.CheckConstraint("ck_tenants_access_state", "access_state IN ('Full','ReadOnly','Suspended')");
                table.CheckConstraint("ck_tenants_grace", "default_late_grace_minutes >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "ix_tenants_access_state",
            table: "tenants",
            column: "access_state");

        migrationBuilder.CreateIndex(
            name: "uq_tenants_owner",
            table: "tenants",
            column: "owner_user_id",
            unique: true);

        // Approved cross-module FK (MODULE-OWNERSHIP-MAP §4): users created by the staged
        // Identity & Access migration that the deployment runner applies first.
        migrationBuilder.AddForeignKey(
            name: "fk_tenants_owner_user",
            table: "tenants",
            column: "owner_user_id",
            principalTable: "users",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_tenants_owner_user",
            table: "tenants");

        migrationBuilder.DropTable(
            name: "tenants");
    }
}
