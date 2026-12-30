using Klyroo.Stack.ApiReference;

// dotnet run --project build/Klyroo.Stack.ApiReference -c Release -- [--root <dir>] [--repo <name>]... [--configuration Release] [--framework net11.0] [--check] [--coverage] [--out <dir>]
//
// Rewrites docs/api-reference.md of every repository (or of each --repo) from the compiled assemblies of its projects and their
// XML documentation. The repositories are the folders next to klyroo-stack (--root: the folder that holds them), and their
// projects must be built first in that configuration and framework (dotnet build -c Release builds both frameworks).
//   --check  writes nothing: lists the pages that differ from the assemblies and exits with 1 when there is one.
//   --coverage  writes nothing: lists the public types that no guide, concept or component page shows and exits with 1 when there is one.
//   --out    writes the pages to <dir>/<repository>/docs/api-reference.md instead, to compare them without touching the repositories.
var root = Arg("--root") ?? Path.GetDirectoryName(FindRepoRoot())!;
var configuration = Arg("--configuration") ?? "Release";
var framework = Arg("--framework") ?? ApiReferenceGenerator.DefaultFramework;
var check = args.Contains("--check");
var output = Arg("--out");
var names = args.Select((a, i) => (a, i)).Where(p => p.a == "--repo" && p.i + 1 < args.Length).Select(p => args[p.i + 1]).ToList();

var repositories = new List<ApiReferenceRepository>();
foreach (var name in names)
{
    if (ApiReferenceRepository.Find(name) is not { } repository)
    {
        Console.Error.WriteLine($"Unknown repository {name}: one of {string.Join(", ", ApiReferenceRepository.All.Select(r => r.Name))}.");
        return 2;
    }
    repositories.Add(repository);
}
if (repositories.Count == 0) repositories.AddRange(ApiReferenceRepository.All);

IReadOnlyDictionary<ApiReferenceRepository, string> pages;
try
{
    if (args.Contains("--coverage"))
    {
        var missing = ApiReferenceGenerator.Coverage(root, repositories, configuration, framework);
        foreach (var (repository, problems) in missing)
        {
            Console.WriteLine($"{repository.Name}: {(problems.Count == 0 ? "every public type is documented" : $"{problems.Count} public types to document")}");
            foreach (var problem in problems) Console.WriteLine($"  {problem}");
        }
        return missing.Any(m => m.Value.Count > 0) ? 1 : 0;
    }
    pages = ApiReferenceGenerator.Render(root, repositories, configuration, framework);
}
catch (FileNotFoundException e)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}

var stale = 0;
foreach (var (repository, page) in pages)
{
    var path = Path.Combine(root, repository.Name, ApiReferenceRepository.RelativePath);
    var current = File.Exists(path) ? File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal) : null;
    if (current == page)
    {
        Console.WriteLine($"{repository.Name}: up to date");
        continue;
    }
    stale++;
    if (check)
    {
        Console.WriteLine($"{repository.Name}: {ApiReferenceRepository.RelativePath} is stale");
        continue;
    }
    var target = output is null ? path : Path.Combine(output, repository.Name, ApiReferenceRepository.RelativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllText(target, page);
    Console.WriteLine($"{repository.Name}: {ApiReferenceRepository.RelativePath} written to {target}");
}
return check && stale > 0 ? 1 : 0;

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
    throw new DirectoryNotFoundException("Klyroo.Stack.slnx not found above the current directory; pass --root.");
}
