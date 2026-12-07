using System.Reflection;
using System.Xml.Linq;

namespace EnglishSchool.ArchitectureTests;

/// <summary>
/// Finds the projects and compiled assemblies under test. Modules are discovered by convention
/// (<c>src/Modules/&lt;Module&gt;/EnglishSchool.Modules.&lt;Module&gt;[.Contracts]</c>), so a new module is covered without
/// touching these tests.
/// </summary>
internal static class Solution
{
    public const string Prefix = "EnglishSchool";
    public const string SharedKernel = "EnglishSchool.SharedKernel";
    public const string Host = "EnglishSchool.Api";

    public static readonly string Root = FindRoot();

    public static string SrcDirectory => Path.Combine(Root, "backend", "src");

    /// <summary>Every module, by name (for example "Identity").</summary>
    public static IReadOnlyList<string> ModuleNames { get; } =
        Directory.GetDirectories(Path.Combine(SrcDirectory, "Modules")).Select(Path.GetFileName).OfType<string>().Order().ToList();

    public static string ModuleProject(string module) => $"EnglishSchool.Modules.{module}";

    public static string ContractsProject(string module) => $"EnglishSchool.Modules.{module}.Contracts";

    public static bool IsContracts(string projectName) =>
        projectName.StartsWith("EnglishSchool.Modules.", StringComparison.Ordinal) &&
        projectName.EndsWith(".Contracts", StringComparison.Ordinal);

    /// <summary>All production projects under src, by name.</summary>
    public static IReadOnlyDictionary<string, string> Projects { get; } =
        Directory.GetFiles(SrcDirectory, "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(p => Path.GetFileNameWithoutExtension(p), p => p);

    /// <summary>Names of the projects a project references directly (from its ProjectReference items).</summary>
    public static IReadOnlyList<string> ProjectReferencesOf(string projectName)
    {
        var document = XDocument.Load(Projects[projectName]);
        return document.Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToList();
    }

    /// <summary>The compiled assembly of a project (copied next to the tests through the Host reference).</summary>
    public static Assembly AssemblyOf(string projectName) => Assembly.Load(projectName);

    /// <summary>Our own assemblies that a compiled assembly actually references.</summary>
    public static IReadOnlyList<string> OwnReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(n => n.StartsWith(Prefix + ".", StringComparison.Ordinal))
            .ToList();

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "backend", "EnglishSchool.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Could not find the repository root.");
    }
}
