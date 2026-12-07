using EnglishSchool.SharedKernel.Events;
using NetArchTest.Rules;

namespace EnglishSchool.ArchitectureTests;

/// <summary>
/// Rules inside a module: Domain code is plain C# (no EF Core, no ASP.NET Core, no Infrastructure or Features), and
/// what crosses module boundaries lives in Contracts.
/// </summary>
public sealed class LayerTests
{
    private static readonly string[] FrameworkNamespaces =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
    ];

    public static TheoryData<string> Modules => new(Solution.ModuleNames);

    [Theory]
    [MemberData(nameof(Modules))]
    public void Domain_does_not_depend_on_ef_core_aspnet_core_or_npgsql(string module)
    {
        var project = Solution.ModuleProject(module);
        var domain = $"{project}.Domain";

        var result = Types.InAssembly(Solution.AssemblyOf(project))
            .That().ResideInNamespace(domain)
            .ShouldNot().HaveDependencyOnAny(FrameworkNamespaces)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Domain_does_not_depend_on_infrastructure_or_features(string module)
    {
        var project = Solution.ModuleProject(module);

        var result = Types.InAssembly(Solution.AssemblyOf(project))
            .That().ResideInNamespace($"{project}.Domain")
            .ShouldNot().HaveDependencyOnAny($"{project}.Infrastructure", $"{project}.Features")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Fact]
    public void Shared_kernel_domain_is_plain_csharp()
    {
        var result = Types.InAssembly(Solution.AssemblyOf(Solution.SharedKernel))
            .That().ResideInNamespace($"{Solution.SharedKernel}.Domain")
            .Or().ResideInNamespace($"{Solution.SharedKernel}.Results")
            .Or().ResideInNamespace($"{Solution.SharedKernel}.Events")
            .ShouldNot().HaveDependencyOnAny(FrameworkNamespaces)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Contracts_do_not_depend_on_ef_core_aspnet_core_or_npgsql(string module)
    {
        var result = Types.InAssembly(Solution.AssemblyOf(Solution.ContractsProject(module)))
            .ShouldNot().HaveDependencyOnAny(FrameworkNamespaces)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Integration_events_are_declared_only_in_contracts(string module)
    {
        var result = Types.InAssembly(Solution.AssemblyOf(Solution.ModuleProject(module)))
            .ShouldNot().ImplementInterface(typeof(IIntegrationEvent))
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Integration events belong in {Solution.ContractsProject(module)}. {Describe(result)}");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Integration_events_are_sealed_records(string module)
    {
        var events = Solution.AssemblyOf(Solution.ContractsProject(module)).GetTypes()
            .Where(t => typeof(IIntegrationEvent).IsAssignableFrom(t) && !t.IsInterface);

        foreach (var type in events)
        {
            type.IsSealed.ShouldBeTrue($"{type.Name} should be sealed");
            type.GetMethod("<Clone>$").ShouldNotBeNull($"{type.Name} should be a record (immutable, value equality)");
        }
    }

    private static string Describe(NetArchTest.Rules.TestResult result) =>
        result.IsSuccessful ? string.Empty : "Offending types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
