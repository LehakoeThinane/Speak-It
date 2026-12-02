using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.SharedKernel.Modules;

/// <summary>
/// A module's entry point. Each module implements this by calling its own <c>AddXModule</c> and
/// <c>MapXEndpoints</c> extension methods. The Host lists modules in one place, so adding a module is a one-line change.
/// </summary>
public interface IModule
{
    /// <summary>Short name, also used as the database schema (for example <c>identity</c>).</summary>
    string Name { get; }

    void AddServices(IServiceCollection services, IConfiguration configuration);

    /// <summary>Maps endpoints onto the versioned API group (<c>/api/v1</c>).</summary>
    void MapEndpoints(IEndpointRouteBuilder api);
}
