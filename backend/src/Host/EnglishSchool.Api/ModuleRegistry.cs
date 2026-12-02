using EnglishSchool.SharedKernel.Modules;

namespace EnglishSchool.Api;

/// <summary>Every module the Host runs. Adding a module is one line here.</summary>
internal static class ModuleRegistry
{
    public static IReadOnlyList<IModule> All { get; } =
    [
        // Modules are added here as they are built (Identity, Notifications, …).
    ];
}
