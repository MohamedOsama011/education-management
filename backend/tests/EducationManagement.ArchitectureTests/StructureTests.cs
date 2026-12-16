using System.Reflection;
using EducationManagement.ArchitectureTests.Infrastructure;
using EducationManagement.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EducationManagement.ArchitectureTests;

/// <summary>Enforces the structural rules of the foundation: Clean Architecture folders and one context per module.</summary>
public sealed class StructureTests
{
    [Fact]
    public void Every_module_has_domain_application_and_infrastructure_folders()
    {
        var missing = new List<string>();

        foreach (var module in ArchitectureModel.Modules)
        {
            var moduleDirectory = Path.Combine(RepositoryPaths.SourceRoot, module.GetName().Name!);

            foreach (var folder in new[] { "Domain", "Application", "Infrastructure" })
            {
                if (!Directory.Exists(Path.Combine(moduleDirectory, folder)))
                {
                    missing.Add($"{module.GetName().Name}/{folder}");
                }
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_module_declares_exactly_one_context()
    {
        var violations = new List<string>();

        foreach (var module in ArchitectureModel.Modules)
        {
            var contexts = ContextTypesIn(module);

            if (contexts.Count != 1)
            {
                violations.Add($"{module.GetName().Name} declares {contexts.Count} DbContext types.");
                continue;
            }

            var context = contexts[0];
            var expectedName = module.GetName().Name!.Split('.').Last() + "DbContext";

            if (context.Name != expectedName)
            {
                violations.Add($"{module.GetName().Name} declares '{context.Name}' instead of '{expectedName}'.");
            }

            if (!typeof(ModuleDbContext).IsAssignableFrom(context))
            {
                violations.Add($"{context.Name} does not derive from ModuleDbContext.");
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_module_implements_the_registration_contract()
    {
        var violations = new List<string>();

        foreach (var module in ArchitectureModel.Modules)
        {
            var implementations = module.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false })
                .Where(type => typeof(EducationManagement.BuildingBlocks.Modules.IModuleRegistration).IsAssignableFrom(type))
                .ToList();

            if (implementations.Count != 1)
            {
                violations.Add($"{module.GetName().Name} implements IModuleRegistration {implementations.Count} times.");
            }
        }

        Assert.Empty(violations);
    }

    private static List<Type> ContextTypesIn(Assembly module) =>
        [.. module.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .Where(type => typeof(DbContext).IsAssignableFrom(type))];
}
