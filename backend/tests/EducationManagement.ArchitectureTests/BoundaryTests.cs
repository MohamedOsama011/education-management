using System.Reflection;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using EducationManagement.ArchitectureTests.Infrastructure;
using Xunit;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace EducationManagement.ArchitectureTests;

/// <summary>
/// Enforces Constitution III.6, III.8, and III.12: the API is the only composition root,
/// BuildingBlocks never depends on a module or the API, and no dependency cycle exists.
/// </summary>
public sealed class BoundaryTests
{
    [Fact]
    public void Building_blocks_do_not_depend_on_modules_or_the_api()
    {
        var violations = new List<string>();

        foreach (var forbidden in ArchitectureModel.Modules.Append(ArchitectureModel.Api))
        {
            var rule = Types().That()
                .ResideInAssembly(ArchitectureModel.BuildingBlocks)
                .Should()
                .NotDependOnAny(Types().That().ResideInAssembly(forbidden))
                .Because("BuildingBlocks is shared infrastructure and must stay dependency-free (Constitution III.8)");

            violations.AddRange(ViolationsOf(rule));
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Modules_do_not_depend_on_the_api_host()
    {
        var violations = new List<string>();

        foreach (var module in ArchitectureModel.Modules)
        {
            var rule = Types().That()
                .ResideInAssembly(module)
                .Should()
                .NotDependOnAny(Types().That().ResideInAssembly(ArchitectureModel.Api))
                .Because("only the API composes modules; modules never depend on the host (Constitution III.6)");

            violations.AddRange(ViolationsOf(rule));
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Api_composes_modules_only_through_their_registration_contract()
    {
        var moduleInternals = Types().That()
            .ResideInNamespaceMatching(@"^EducationManagement\.Modules\.[^.]+\.Infrastructure(\..*)?$")
            .As("module Infrastructure types");

        var rule = Types().That()
            .ResideInAssembly(ArchitectureModel.Api)
            .Should()
            .NotDependOnAny(moduleInternals)
            .Because("the composition root registers modules through IModuleRegistration, never through internals");

        Assert.Empty(ViolationsOf(rule));
    }

    [Fact]
    public void Module_dependency_graph_has_no_cycles()
    {
        var moduleNames = ArchitectureModel.Modules
            .Select(module => module.GetName().Name!)
            .ToHashSet(StringComparer.Ordinal);

        var graph = ArchitectureModel.Modules.ToDictionary(
            module => module.GetName().Name!,
            module => module.GetReferencedAssemblies()
                .Select(reference => reference.Name!)
                .Where(moduleNames.Contains)
                .ToArray(),
            StringComparer.Ordinal);

        var cycle = FindCycle(graph);

        Assert.True(cycle.Count == 0, $"Module dependency cycle detected: {string.Join(" -> ", cycle)}");
    }

    private static IReadOnlyList<string> ViolationsOf(IArchRule rule) =>
        [.. rule.Evaluate(ArchitectureModel.Architecture)
            .Where(result => !result.Passed)
            .Select(result => result.Description)];

    private static IReadOnlyList<string> FindCycle(IReadOnlyDictionary<string, string[]> graph)
    {
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var path = new List<string>();

        foreach (var node in graph.Keys)
        {
            if (Visit(node, graph, visiting, visited, path, out var cycle))
            {
                return cycle;
            }
        }

        return [];
    }

    private static bool Visit(
        string node,
        IReadOnlyDictionary<string, string[]> graph,
        HashSet<string> visiting,
        HashSet<string> visited,
        List<string> path,
        out IReadOnlyList<string> cycle)
    {
        cycle = [];

        if (visited.Contains(node))
        {
            return false;
        }

        if (visiting.Contains(node))
        {
            var start = path.IndexOf(node);
            cycle = [.. path.Skip(start), node];
            return true;
        }

        visiting.Add(node);
        path.Add(node);

        foreach (var dependency in graph[node])
        {
            if (Visit(dependency, graph, visiting, visited, path, out cycle))
            {
                return true;
            }
        }

        path.RemoveAt(path.Count - 1);
        visiting.Remove(node);
        visited.Add(node);
        return false;
    }
}
