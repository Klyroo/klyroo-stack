using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Klyroo.Stack.ApiReference;

/// <summary>
/// The compiled assemblies of the documented projects, read as metadata by one Roslyn compilation together with
/// everything they reference: the other Klyroo assemblies, the NuGet packages of <c>obj/project.assets.json</c> and the
/// reference assemblies of the shared frameworks. Nothing is loaded into the process.
/// </summary>
public sealed class ApiAssemblies
{
    private readonly Dictionary<string, IAssemblySymbol> _documented = new(StringComparer.Ordinal);

    private ApiAssemblies(CSharpCompilation compilation) => Compilation = compilation;

    /// <summary>The compilation that holds every reference.</summary>
    public CSharpCompilation Compilation { get; }

    /// <summary>The XML documentation of the assemblies of <see cref="Compilation"/>.</summary>
    public DocStore Docs { get; private set; } = null!;

    /// <summary>The assembly a documented project builds.</summary>
    public IAssemblySymbol this[string project] => _documented[project];

    /// <summary>The path of the assembly a project of a repository builds.</summary>
    public static string AssemblyPath(string root, string repository, string project, string configuration, string framework) =>
        Path.Combine(root, repository, "src", project, "bin", configuration, framework, project + ".dll");

    /// <summary>
    /// Reads the assemblies of the projects of <paramref name="repositories"/>, built in <paramref name="configuration"/> for
    /// <paramref name="framework"/> under <paramref name="root"/>, the folder that holds the repositories.
    /// </summary>
    public static ApiAssemblies Load(string root, IEnumerable<ApiReferenceRepository> repositories, string configuration, string framework)
    {
        var documented = new List<(string Project, string Path)>();
        foreach (var repository in repositories)
        {
            foreach (var project in repository.Projects)
            {
                var path = AssemblyPath(root, repository.Name, project, configuration, framework);
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException(
                        $"{path} not found: build {repository.Name}/src/{project} first (dotnet build -c {configuration} -f {framework}).", path);
                }
                documented.Add((project, path));
            }
        }
        return Load(documented, framework);
    }

    /// <summary>
    /// Reads assemblies given by path, keyed by project name. Their references are looked for next to them, in the
    /// <c>obj/project.assets.json</c> of their project (<c>bin/&lt;configuration&gt;/&lt;framework&gt;/../../../obj</c>) and in the
    /// shared frameworks of <paramref name="framework"/>.
    /// </summary>
    public static ApiAssemblies Load(IReadOnlyList<(string Project, string Path)> documented, string framework)
    {
        // A file name maps to one path: the first one found wins, so the documented assemblies come first, then the copies of the
        // Klyroo assemblies next to them, then the packages they were compiled against, then the shared frameworks.
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Add(string path)
        {
            if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && File.Exists(path)) files.TryAdd(Path.GetFileName(path), path);
        }

        foreach (var (_, path) in documented) Add(path);
        foreach (var (_, path) in documented)
        {
            foreach (var file in Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.dll").Order(StringComparer.Ordinal)) Add(file);
        }
        foreach (var (_, path) in documented)
        {
            foreach (var file in PackageAssemblies(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", "..", "..", "obj", "project.assets.json")), framework)) Add(file);
        }
        foreach (var file in FrameworkReferences(framework)) Add(file);

        var references = files.Values.Order(StringComparer.Ordinal).ToDictionary(p => p, p => MetadataReference.CreateFromFile(p), StringComparer.Ordinal);
        var compilation = CSharpCompilation.Create(
            "Klyroo.ApiReference",
            references: references.Values,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
                .WithMetadataImportOptions(MetadataImportOptions.Public));

        var assemblies = new ApiAssemblies(compilation);
        foreach (var (project, path) in documented)
        {
            if (compilation.GetAssemblyOrModuleSymbol(references[path]) is not IAssemblySymbol assembly)
            {
                throw new InvalidOperationException($"{path} is not a .NET assembly.");
            }
            assemblies._documented[project] = assembly;
        }
        assemblies.Docs = new DocStore(compilation, symbol =>
            compilation.GetMetadataReference(symbol) is PortableExecutableReference { FilePath: { } file } ? Path.ChangeExtension(file, ".xml") : null);
        return assemblies;
    }

    /// <summary>The compile assets of the packages a project restored for <paramref name="framework"/>.</summary>
    private static IEnumerable<string> PackageAssemblies(string assetsFile, string framework)
    {
        if (!File.Exists(assetsFile)) yield break;
        using var json = JsonDocument.Parse(File.ReadAllBytes(assetsFile));
        var rootElement = json.RootElement;
        if (!rootElement.TryGetProperty("targets", out var targets) || !targets.TryGetProperty(framework, out var target)) yield break;
        var folders = rootElement.GetProperty("packageFolders").EnumerateObject().Select(p => p.Name).ToList();
        var libraries = rootElement.GetProperty("libraries");
        foreach (var package in target.EnumerateObject())
        {
            if (package.Value.GetProperty("type").GetString() != "package" || !package.Value.TryGetProperty("compile", out var compile)) continue;
            var folder = libraries.GetProperty(package.Name).GetProperty("path").GetString()!;
            foreach (var asset in compile.EnumerateObject())
            {
                if (Path.GetFileName(asset.Name) == "_._") continue;
                foreach (var packages in folders)
                {
                    var path = Path.Combine(packages, folder, asset.Name);
                    if (File.Exists(path))
                    {
                        yield return path;
                        break;
                    }
                }
            }
        }
    }

    /// <summary>The assemblies of the shared frameworks the documented assemblies are read against (see <see cref="FrameworkDirectories"/>).</summary>
    public static IReadOnlyList<string> FrameworkReferences(string framework) =>
        FrameworkDirectories(framework).SelectMany(d => Directory.EnumerateFiles(d, "*.dll").Order(StringComparer.Ordinal)).ToList();

    /// <summary>
    /// The reference assemblies (with their XML documentation) of Microsoft.NETCore.App and Microsoft.AspNetCore.App for
    /// <paramref name="framework"/>, from the targeting packs of the SDK, or the shared frameworks of the runtime when the packs
    /// are missing.
    /// </summary>
    private static IEnumerable<string> FrameworkDirectories(string framework)
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var dotnet = Path.GetFullPath(Path.Combine(runtime, "..", "..", ".."));
        foreach (var name in new[] { "Microsoft.NETCore.App", "Microsoft.AspNetCore.App" })
        {
            var pack = Path.Combine(dotnet, "packs", name + ".Ref");
            var reference = Directory.Exists(pack)
                ? Directory.EnumerateDirectories(pack).OrderByDescending(VersionOf).Select(v => Path.Combine(v, "ref", framework)).FirstOrDefault(Directory.Exists)
                : null;
            if (reference is not null)
            {
                yield return reference;
                continue;
            }
            var shared = Path.Combine(dotnet, "shared", name);
            var major = framework.StartsWith("net", StringComparison.Ordinal) ? framework[3..].Split('.')[0] + "." : "";
            var directory = Directory.Exists(shared)
                ? Directory.EnumerateDirectories(shared).Where(d => Path.GetFileName(d).StartsWith(major, StringComparison.Ordinal)).OrderByDescending(VersionOf).FirstOrDefault()
                : null;
            if (directory is not null) yield return directory;
        }
    }

    private static Version VersionOf(string directory) =>
        Version.TryParse(Path.GetFileName(directory).Split('-')[0], out var version) ? version : new Version(0, 0);
}
