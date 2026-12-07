namespace EnglishSchool.ArchitectureTests;

/// <summary>
/// CLAUDE.md boundary rules, checked on both the project files (intent) and the compiled assemblies (what the code
/// really uses):
/// 1. A module never touches another module's internals: it may reference only another module's Contracts.
/// 2. Contracts reference only SharedKernel.
/// 3. SharedKernel references no module.
/// 4. Nothing references the Host.
/// </summary>
public sealed class ModuleBoundaryTests
{
    public static TheoryData<string> Modules => new(Solution.ModuleNames);

    [Fact]
    public void Modules_are_discovered()
    {
        // Guards against the discovery silently finding nothing, which would make every rule pass.
        Solution.ModuleNames.ShouldContain("Identity");
        Solution.ModuleNames.ShouldContain("Notifications");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Every_module_has_an_implementation_and_a_contracts_project(string module)
    {
        Solution.Projects.ShouldContainKey(Solution.ModuleProject(module));
        Solution.Projects.ShouldContainKey(Solution.ContractsProject(module));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Module_projects_reference_only_shared_kernel_and_contracts(string module)
    {
        var references = Solution.ProjectReferencesOf(Solution.ModuleProject(module));

        references.ShouldAllBe(
            r => r == Solution.SharedKernel || Solution.IsContracts(r),
            $"{Solution.ModuleProject(module)} may reference only SharedKernel and other modules' .Contracts, but references: {string.Join(", ", references)}");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Module_assemblies_use_only_shared_kernel_and_contracts(string module)
    {
        var references = Solution.OwnReferencesOf(Solution.AssemblyOf(Solution.ModuleProject(module)));

        references.ShouldAllBe(
            r => r == Solution.SharedKernel || Solution.IsContracts(r),
            $"{Solution.ModuleProject(module)} uses: {string.Join(", ", references)}");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Contracts_reference_only_shared_kernel(string module)
    {
        var project = Solution.ContractsProject(module);

        Solution.ProjectReferencesOf(project).ShouldAllBe(r => r == Solution.SharedKernel);
        Solution.OwnReferencesOf(Solution.AssemblyOf(project)).ShouldAllBe(r => r == Solution.SharedKernel);
    }

    [Fact]
    public void Shared_kernel_references_no_module_and_not_the_host()
    {
        Solution.ProjectReferencesOf(Solution.SharedKernel).ShouldBeEmpty();
        Solution.OwnReferencesOf(Solution.AssemblyOf(Solution.SharedKernel)).ShouldBeEmpty();
    }

    [Fact]
    public void No_production_project_references_the_host()
    {
        foreach (var project in Solution.Projects.Keys.Where(p => p != Solution.Host))
        {
            Solution.ProjectReferencesOf(project).ShouldNotContain(Solution.Host, $"{project} references the Host");
        }
    }
}
