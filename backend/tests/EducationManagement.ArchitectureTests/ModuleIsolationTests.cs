using System.Reflection;
using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using EducationManagement.ArchitectureTests.Infrastructure;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace EducationManagement.ArchitectureTests;

/// <summary>
/// Enforces Constitution III.7: a module never depends on another module's Domain or
/// Infrastructure types. Application-level contracts stay allowed.
/// </summary>
public sealed class ModuleIsolationTests
{
    [Fact]
    public void Modules_do_not_depend_on_another_modules_domain_or_infrastructure()
    {
        var violations = new List<string>();

        foreach (var source in ArchitectureModel.Modules)
        {
            foreach (var target in ArchitectureModel.Modules)
            {
                if (ReferenceEquals(source, target))
                {
                    continue;
                }

                var rule = Types().That()
                    .ResideInAssembly(source)
                    .Should()
                    .NotDependOnAny(ImplementationTypesOf(target))
                    .Because(
                        $"{source.GetName().Name} must not reference {target.GetName().Name} Domain or Infrastructure types");

                violations.AddRange(
                    rule.Evaluate(ArchitectureModel.Architecture)
                        .Where(result => !result.Passed)
                        .Select(result => $"{source.GetName().Name}: {result.Description}"));
            }
        }

        Assert.Empty(violations);
    }

    private static IObjectProvider<IType> ImplementationTypesOf(Assembly module)
    {
        var root = Regex.Escape(module.GetName().Name!);

        return Types().That()
            .ResideInNamespaceMatching($"^{root}\\.(Domain|Infrastructure)(\\..*)?$")
            .As($"{module.GetName().Name} Domain/Infrastructure");
    }
}

