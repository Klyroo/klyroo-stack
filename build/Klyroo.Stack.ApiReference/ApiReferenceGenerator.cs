namespace Klyroo.Stack.ApiReference;

/// <summary>Renders the API reference pages of several repositories from one read of their assemblies.</summary>
public static class ApiReferenceGenerator
{
    /// <summary>
    /// The framework whose build is documented. The libraries build the same public API for every framework they target; this
    /// one is the framework of the test projects, so <c>dotnet test</c> of klyroo-stack has built it for every documented project.
    /// </summary>
    public const string DefaultFramework = "net11.0";

    /// <summary>The page of each repository, in the order given.</summary>
    public static IReadOnlyDictionary<ApiReferenceRepository, string> Render(
        string root, IReadOnlyList<ApiReferenceRepository> repositories, string configuration = "Release", string framework = DefaultFramework)
    {
        var assemblies = ApiAssemblies.Load(root, repositories, configuration, framework);
        var pages = new Dictionary<ApiReferenceRepository, string>();
        foreach (var repository in repositories) pages[repository] = ApiReferenceWriter.Render(repository, assemblies);
        return pages;
    }

    /// <summary>What the hand-written pages of each repository do not show of its public API (<see cref="ApiCoverage.Missing"/>).</summary>
    public static IReadOnlyDictionary<ApiReferenceRepository, IReadOnlyList<string>> Coverage(
        string root, IReadOnlyList<ApiReferenceRepository> repositories, string configuration = "Release", string framework = DefaultFramework)
    {
        var assemblies = ApiAssemblies.Load(root, repositories, configuration, framework);
        return repositories.ToDictionary(r => r, r => ApiCoverage.Missing(r, assemblies, ApiCoverage.ReadPages(root, r)));
    }
}
