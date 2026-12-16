using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EducationManagement.BuildingBlocks.Modules;

/// <summary>
/// Registration contract a module exposes to the API composition root. The root can compose
/// modules without referencing their internal types (Constitution III.6).
/// </summary>
public interface IModuleRegistration
{
    /// <summary>Gets the approved module name.</summary>
    string ModuleName { get; }

    /// <summary>Registers the module's services and its own persistence configuration.</summary>
    void Register(IServiceCollection services, IConfiguration configuration);
}
