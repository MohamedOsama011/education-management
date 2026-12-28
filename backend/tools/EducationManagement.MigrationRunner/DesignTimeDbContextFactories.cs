using EducationManagement.Modules.IdentityAccess.Infrastructure;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EducationManagement.MigrationRunner;

/// <summary>
/// Design-time factories used only by EF Core tooling (<c>dotnet ef migrations add</c>). They
/// never connect; the connection string is a placeholder unless discovery is run against a real
/// deployment-time invocation (the runner itself reads <c>ConnectionStrings__Default</c>).
/// </summary>
public sealed class IdentityAccessDbContextFactory : IDesignTimeDbContextFactory<IdentityAccessDbContext>
{
    public IdentityAccessDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<IdentityAccessDbContext>().UseNpgsql(DesignTimeConnectionString).Options);

    internal static string DesignTimeConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Default")
        ?? "Host=localhost;Database=education_management_designtime;Username=designtime;Password=designtime";
}

/// <summary>Design-time factory for the Tenant Workspace context.</summary>
public sealed class TenantWorkspaceDbContextFactory : IDesignTimeDbContextFactory<TenantWorkspaceDbContext>
{
    public TenantWorkspaceDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TenantWorkspaceDbContext>().UseNpgsql(IdentityAccessDbContextFactory.DesignTimeConnectionString).Options);
}

/// <summary>Design-time factory for the Platform Operations context.</summary>
public sealed class PlatformOperationsDbContextFactory : IDesignTimeDbContextFactory<PlatformOperationsDbContext>
{
    public PlatformOperationsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PlatformOperationsDbContext>().UseNpgsql(IdentityAccessDbContextFactory.DesignTimeConnectionString).Options);
}
