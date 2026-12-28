using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationManagement.Modules.PlatformOperations.Migrations;

/// <inheritdoc />
public partial class InitialPlatformOperations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "audit_logs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_membership_id = table.Column<Guid>(type: "uuid", nullable: true),
                platform_admin_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                action = table.Column<string>(type: "text", nullable: false),
                entity_type = table.Column<string>(type: "text", nullable: false),
                entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                before_json = table.Column<string>(type: "jsonb", nullable: true),
                after_json = table.Column<string>(type: "jsonb", nullable: true),
                reason = table.Column<string>(type: "text", nullable: true),
                occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                client_ip = table.Column<IPAddress>(type: "inet", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_logs", x => x.id);
                table.CheckConstraint("ck_audit_logs_actor", "actor_user_id IS NOT NULL OR actor_membership_id IS NOT NULL OR platform_admin_user_id IS NOT NULL");
            });

        migrationBuilder.CreateTable(
            name: "plans",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                monthly_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "EGP"),
                trial_days = table.Column<int>(type: "integer", nullable: false, defaultValue: 14),
                grace_days = table.Column<int>(type: "integer", nullable: false, defaultValue: 7),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_plans", x => x.id);
                table.CheckConstraint("ck_plans_grace", "grace_days >= 0");
                table.CheckConstraint("ck_plans_price", "monthly_price >= 0");
                table.CheckConstraint("ck_plans_trial", "trial_days >= 0");
            });

        migrationBuilder.CreateTable(
            name: "tenant_subscriptions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "text", nullable: false, defaultValue: "Trial"),
                trial_starts_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                trial_ends_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                current_period_starts_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                current_period_ends_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                grace_ends_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenant_subscriptions", x => x.id);
                table.CheckConstraint("ck_tenant_subscriptions_grace", "grace_ends_at_utc IS NULL OR current_period_ends_at_utc IS NULL OR grace_ends_at_utc > current_period_ends_at_utc");
                table.CheckConstraint("ck_tenant_subscriptions_period", "(current_period_starts_at_utc IS NULL) = (current_period_ends_at_utc IS NULL)");
                table.CheckConstraint("ck_tenant_subscriptions_period_order", "current_period_starts_at_utc IS NULL OR current_period_ends_at_utc > current_period_starts_at_utc");
                table.CheckConstraint("ck_tenant_subscriptions_status", "status IN ('Trial','Active','GracePeriod','ReadOnly')");
                table.CheckConstraint("ck_tenant_subscriptions_trial", "trial_ends_at_utc > trial_starts_at_utc");
                table.ForeignKey(
                    name: "fk_tenant_subscriptions_plan",
                    column: x => x.plan_id,
                    principalTable: "plans",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_correlation",
            table: "audit_logs",
            column: "correlation_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_entity",
            table: "audit_logs",
            columns: new[] { "entity_type", "entity_id" });

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_tenant_occurred",
            table: "audit_logs",
            columns: new[] { "tenant_id", "occurred_at_utc" });

        migrationBuilder.CreateIndex(
            name: "uq_plans_code",
            table: "plans",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_tenant_subscriptions_plan_id",
            table: "tenant_subscriptions",
            column: "plan_id");

        migrationBuilder.CreateIndex(
            name: "uq_tenant_subscriptions_tenant",
            table: "tenant_subscriptions",
            column: "tenant_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_tenant_subscriptions_tenant_id",
            table: "tenant_subscriptions",
            columns: new[] { "tenant_id", "id" },
            unique: true);

        // Approved cross-module FKs (MODULE-OWNERSHIP-MAP §4), applied after tenants/users/
        // tenant_memberships exist in the deployment runner's staged order.
        migrationBuilder.AddForeignKey(
            name: "fk_tenant_subscriptions_tenant",
            table: "tenant_subscriptions",
            column: "tenant_id",
            principalTable: "tenants",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_audit_logs_tenant",
            table: "audit_logs",
            column: "tenant_id",
            principalTable: "tenants",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_audit_logs_actor_user",
            table: "audit_logs",
            column: "actor_user_id",
            principalTable: "users",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_audit_logs_actor_membership",
            table: "audit_logs",
            column: "actor_membership_id",
            principalTable: "tenant_memberships",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        // Append-only enforcement: UPDATE/DELETE on audit_logs always fails.
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION prevent_audit_log_mutation() RETURNS trigger AS $$
            BEGIN
                RAISE EXCEPTION 'audit_logs are append-only';
            END;
            $$ LANGUAGE plpgsql;
            """);

        migrationBuilder.Sql(
            """
            CREATE TRIGGER trg_audit_logs_no_update
            BEFORE UPDATE OR DELETE ON audit_logs
            FOR EACH ROW EXECUTE FUNCTION prevent_audit_log_mutation();
            """);

        // Constitution VIII.3 / FR-028: the application role may only INSERT/SELECT audit_logs.
        // The role is deployment-owned; grant only when it exists (created by the DBA/runbook
        // before this migration in deployed environments; test fixture provisions it likewise).
        migrationBuilder.Sql(
            """
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'education_management_app') THEN
                    GRANT SELECT, INSERT ON audit_logs TO education_management_app;
                    REVOKE UPDATE, DELETE, TRUNCATE ON audit_logs FROM education_management_app;
                END IF;
            END $$;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_audit_logs_no_update ON audit_logs;");
        migrationBuilder.Sql("DROP FUNCTION IF EXISTS prevent_audit_log_mutation();");

        migrationBuilder.DropTable(
            name: "audit_logs");

        migrationBuilder.DropTable(
            name: "tenant_subscriptions");

        migrationBuilder.DropTable(
            name: "plans");
    }
}
