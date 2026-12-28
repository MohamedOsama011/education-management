using System.Text.RegularExpressions;
using EducationManagement.ArchitectureTests.Infrastructure;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using EducationManagement.Modules.IdentityAccess.Infrastructure.Identity;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EducationManagement.ArchitectureTests;

/// <summary>
/// Sprint 2 schema/boundary guards: approved table ownership per context, no <c>AspNet*</c>
/// tables, custom Identity store mapped to <c>users.password_hash</c>, and every database
/// foreign key in the Sprint 2 migrations belongs to the approved allow-list
/// (<c>MODULE-OWNERSHIP-MAP</c> §4 for the seven Sprint 2 tables).
/// </summary>
public sealed partial class AuthSchemaAndBoundaryTests
{
    private const string DummyConnectionString =
        "Host=localhost;Port=5432;Database=education_management_designtime;Username=designtime;Password=designtime";

    private static readonly HashSet<string> ApprovedForeignKeyNames = new(StringComparer.Ordinal)
    {
        "fk_refresh_tokens_user",
        "fk_refresh_tokens_replaced_by",
        "fk_tenant_memberships_user",
        "fk_tenants_owner_user",
        "fk_tenant_memberships_tenant",
        "fk_tenant_subscriptions_plan",
        "fk_tenant_subscriptions_tenant",
        "fk_audit_logs_tenant",
        "fk_audit_logs_actor_user",
        "fk_audit_logs_actor_membership",
    };

    [Fact]
    public void Identity_access_model_maps_only_approved_tables()
    {
        using var context = new IdentityAccessDbContext(
            new DbContextOptionsBuilder<IdentityAccessDbContext>().UseNpgsql(DummyConnectionString).Options);

        Assert.Equal(
            ["refresh_tokens", "tenant_memberships", "users"],
            [.. context.Model.GetEntityTypes().Select(entity => entity.GetTableName()!).Order(StringComparer.Ordinal)]);
    }

    [Fact]
    public void Tenant_workspace_and_platform_operations_models_map_only_approved_tables()
    {
        using var tenants = new TenantWorkspaceDbContext(
            new DbContextOptionsBuilder<TenantWorkspaceDbContext>().UseNpgsql(DummyConnectionString).Options);
        Assert.Equal(
            ["tenants"],
            [.. tenants.Model.GetEntityTypes().Select(entity => entity.GetTableName()!).Order(StringComparer.Ordinal)]);

        using var platform = new PlatformOperationsDbContext(
            new DbContextOptionsBuilder<PlatformOperationsDbContext>().UseNpgsql(DummyConnectionString).Options);
        Assert.Equal(
            ["audit_logs", "plans", "tenant_subscriptions"],
            [.. platform.Model.GetEntityTypes().Select(entity => entity.GetTableName()!).Order(StringComparer.Ordinal)]);
    }

    [Fact]
    public void No_model_maps_to_aspnet_tables_and_identity_store_uses_approved_columns()
    {
        using var context = new IdentityAccessDbContext(
            new DbContextOptionsBuilder<IdentityAccessDbContext>().UseNpgsql(DummyConnectionString).Options);

        var userEntity = context.Model.FindEntityType(typeof(User));
        Assert.NotNull(userEntity);
        Assert.Equal("users", userEntity.GetTableName());
        Assert.NotNull(userEntity.FindProperty(nameof(User.PasswordHash)));
        Assert.Equal(
            "password_hash",
            userEntity.FindProperty(nameof(User.PasswordHash))!.GetColumnName());

        Assert.Contains(typeof(ApprovedUserStore).GetInterfaces(), type => type.Name == "IUserStore`1");
        Assert.Contains(typeof(ApprovedUserStore).GetInterfaces(), type => type.Name == "IUserPasswordStore`1");
    }

    [Fact]
    public void Every_sprint2_database_foreign_key_is_on_the_approved_allow_list()
    {
        var migrationFiles = Directory
            .EnumerateFiles(RepositoryPaths.SourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => !file.EndsWith(".Designer.cs", StringComparison.Ordinal)
                && !file.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal));

        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in migrationFiles)
        {
            var text = File.ReadAllText(file);
            foreach (Match match in ForeignKeyName().Matches(text))
            {
                found.Add(match.Groups[1].Value);
            }
        }

        Assert.NotEmpty(found);
        Assert.Subset(ApprovedForeignKeyNames, found);
        Assert.Equal(ApprovedForeignKeyNames, found);
    }

    [Fact]
    public void Audit_append_only_guard_exists_in_platform_operations_migration()
    {
        var folder = Path.Combine(
            RepositoryPaths.SourceRoot,
            "EducationManagement.Modules.PlatformOperations",
            "Migrations");
        var migration = Directory.EnumerateFiles(folder, "*_*.cs")
            .Single(file => !file.EndsWith(".Designer.cs", StringComparison.Ordinal)
                && !file.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal));

        var text = File.ReadAllText(migration);
        Assert.Contains("trg_audit_logs_no_update", text, StringComparison.Ordinal);
        Assert.Contains("prevent_audit_log_mutation", text, StringComparison.Ordinal);
    }

    [GeneratedRegex("name:\\s*\"(fk_[a-z_]+)\"")]
    private static partial Regex ForeignKeyName();
}
