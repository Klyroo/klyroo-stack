using System.Text.RegularExpressions;

namespace Klyroo.Stack.ApiReference;

/// <summary>
/// One repository of the family and the assemblies its <c>docs/api-reference.md</c> documents, in the order of the page:
/// every packable project of <c>src/</c> that ships an assembly, except the native MAUI controls (see <see cref="ExclusionReason"/>).
/// </summary>
/// <param name="Name">The folder of the repository, next to klyroo-stack, such as <c>klyroo-table</c>.</param>
/// <param name="Title">The library name in the title of the page.</param>
/// <param name="Projects">The projects of <c>src/</c> the page documents, in order; each builds an assembly of the same name.</param>
public sealed record ApiReferenceRepository(string Name, string Title, IReadOnlyList<string> Projects)
{
    /// <summary>The path of the page in a repository.</summary>
    public const string RelativePath = "docs/api-reference.md";

    /// <summary>The thirteen repositories, each with its documented projects.</summary>
    public static IReadOnlyList<ApiReferenceRepository> All { get; } =
    [
        new("klyroo-ui", "Klyroo.UI", ["Klyroo.UI", "Klyroo.UI.Tokens", "Klyroo.UI.Server", "Klyroo.UI.Images", "Klyroo.UI.Images.Local"]),
        new("klyroo-hotkey", "Klyroo.Hotkey", ["Klyroo.Hotkey"]),
        new("klyroo-query", "Klyroo.Query", ["Klyroo.Query.Core", "Klyroo.Query.EntityFrameworkCore", "Klyroo.Query"]),
        new("klyroo-db", "Klyroo.DB", ["Klyroo.DB.Core", "Klyroo.DB", "Klyroo.DB.Sqlite"]),
        new("klyroo-table", "Klyroo.Table", ["Klyroo.Table.Core", "Klyroo.Table"]),
        new("klyroo-form", "Klyroo.Form", ["Klyroo.Form.Core", "Klyroo.Form", "Klyroo.Form.DataAnnotations"]),
        new("klyroo-charts", "Klyroo.Charts", ["Klyroo.Charts.Core", "Klyroo.Charts"]),
        new("klyroo-dashboard", "Klyroo.Dashboard", ["Klyroo.Dashboard.Core", "Klyroo.Dashboard"]),
        new("klyroo-display", "Klyroo.Display", ["Klyroo.Display.Core", "Klyroo.Display"]),
        new("klyroo-spreadsheet", "Klyroo.Spreadsheet", ["Klyroo.Spreadsheet.Core", "Klyroo.Spreadsheet"]),
        new("klyroo-guides", "Klyroo.Guides", ["Klyroo.Guides.Core", "Klyroo.Guides"]),
        new("klyroo-agent", "Klyroo.Agent", ["Klyroo.Agent.Core", "Klyroo.Agent", "Klyroo.Agent.AI", "Klyroo.Agent.Chat"]),
        new("klyroo-stack", "Klyroo.Stack", ["Klyroo.Stack.Core", "Klyroo.Stack"]),
    ];

    /// <summary>Finds a repository by its folder name.</summary>
    public static ApiReferenceRepository? Find(string name) =>
        All.FirstOrDefault(r => string.Equals(r.Name, name.TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Why a project of <c>src/</c> has no place in the page, or <see langword="null"/> when it must be listed in <see cref="Projects"/>.
    /// A project is left out when it is not packed (<c>IsPackable</c> false), when its package carries no assembly of its own
    /// (<c>IncludeBuildOutput</c> false), when it is a .NET tool, or when it is a native MAUI package: those build only with the
    /// MAUI workload, which the CI and the test machines do not install, so their assemblies cannot be read here.
    /// </summary>
    public static string? ExclusionReason(string projectName, string projectFile)
    {
        if (projectName.EndsWith(".Maui", StringComparison.Ordinal)) return "native MAUI package";
        if (Has(projectFile, "IsPackable", "false")) return "not packed";
        if (Has(projectFile, "IncludeBuildOutput", "false")) return "no assembly in the package";
        if (Has(projectFile, "PackAsTool", "true")) return ".NET tool";
        return null;
    }

    private static bool Has(string projectFile, string property, string value) =>
        Regex.IsMatch(projectFile, $@"<{property}>\s*{value}\s*</{property}>", RegexOptions.IgnoreCase);
}
