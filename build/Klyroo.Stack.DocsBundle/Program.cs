using System.Text.Json;
using Klyroo.Stack.BundleGenerator;
using Klyroo.Stack.Mcp.Markdown;
using Klyroo.Stack.Mcp.Model;

// dotnet run --project build/Klyroo.Stack.DocsBundle -- [--repo <dir>] [--out <docs-bundle.json>] [--skill-reference] [--component-pages]
//
//   --out              writes the docs bundle (the build of src/Klyroo.Stack.Mcp.Core does this and embeds the result).
//   --skill-reference  rewrites skills/klyroo-ui/references/components.md, the generated part of the agent skill.
//   --component-pages  rewrites docs/components.md, docs/components/*.md and the generated part of the nav in docs/site.yml of klyroo-ui and of the libraries that have components in the bundle (table, form, dashboard, display, spreadsheet, guides),
//                      the component pages of their documentation sites, and docs/components.md of this repository, the index of the hub site.
var repo = Arg("--repo") ?? FindRepoRoot();
var output = Arg("--out");
var skill = args.Contains("--skill-reference");
var pages = args.Contains("--component-pages");
if (output is null && !skill && !pages)
{
    Console.Error.WriteLine("Nothing to do: pass --out <file>, --skill-reference and/or --component-pages.");
    return 2;
}

// The sister packages whose themes the bundle lists next to those of Klyroo.UI.
var bundle = BundleBuilder.Build(repo, [typeof(Klyroo.Table.KlyrooTableOptions)]);
if (output is not null)
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
    File.WriteAllText(output, JsonSerializer.Serialize(bundle, DocsBundle.JsonOptions));
    Console.WriteLine($"docs bundle: {bundle.Components.Count} components, {bundle.Guides.Count} guides, {bundle.Icons.Count} icons -> {output}");
}
if (skill)
{
    var uiRoot = Path.GetFullPath(Path.Combine(repo, "..", "klyroo-ui"));
    var path = Path.Combine(Directory.Exists(uiRoot) ? uiRoot : repo, SkillReference.RelativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, SkillReference.Components(bundle));
    Console.WriteLine($"skill reference -> {path}");
}
if (pages)
{
    // The libraries that have components in the docs bundle: the repository next to this one and the package its components come from (null: Klyroo.UI itself).
    foreach (var (repository, package) in new (string, string?)[]
    {
        ("klyroo-ui", null), ("klyroo-table", "Klyroo.Table"), ("klyroo-form", "Klyroo.Form"), ("klyroo-dashboard", "Klyroo.Dashboard"),
        ("klyroo-display", "Klyroo.Display"), ("klyroo-spreadsheet", "Klyroo.Spreadsheet"), ("klyroo-guides", "Klyroo.Guides"), ("klyroo-agent", "Klyroo.Agent.Chat"),
    })
    {
        var root = Path.GetFullPath(Path.Combine(repo, "..", repository));
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"{root} not found: --component-pages writes into the repositories next to this one.");
        ComponentPagesWriter.Write(bundle, package, Path.Combine(root, "docs"));
    }

    // The hub site, in this repository, lists them all: klyroo.xyz/components/.
    File.WriteAllText(Path.Combine(repo, "docs", ComponentPages.IndexFile), ComponentPages.HubIndex(bundle));
    Console.WriteLine("component pages: the hub index -> docs/components.md");
}
return 0;

string? Arg(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Klyroo.Stack.slnx"))) return dir.FullName;
    }
    throw new DirectoryNotFoundException("Klyroo.Stack.slnx not found above the current directory; pass --repo.");
}
