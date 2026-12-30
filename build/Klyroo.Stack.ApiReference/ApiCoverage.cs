using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Klyroo.Stack.ApiReference;

/// <summary>
/// Finds the public types of a repository that its hand-written documentation never shows. The API reference lists every type, but a
/// list does not teach: a type of the supported API also has its place in a guide, a concept or a component page.
/// </summary>
public static partial class ApiCoverage
{
    /// <summary>
    /// The types of <paramref name="repository"/> that are missing from <paramref name="documentation"/>, sorted by name, each with what is expected:
    /// a component that a page can place in its markup needs an example (<c>&lt;KlyButton</c> in a code block), a static class of extension
    /// methods needs an example that calls one of them, and any other type needs to be named.
    /// </summary>
    /// <param name="repository">The repository, whose projects <paramref name="assemblies"/> must hold.</param>
    /// <param name="assemblies">The compiled assemblies.</param>
    /// <param name="documentation">The Markdown pages, without the API reference.</param>
    public static IReadOnlyList<string> Missing(ApiReferenceRepository repository, ApiAssemblies assemblies, IEnumerable<string> documentation)
    {
        var text = string.Join('\n', documentation);
        var words = Words(text);
        var code = string.Join('\n', CodeBlock().Matches(text).Select(m => m.Value));
        var codeWords = Words(code);

        return [.. repository.Projects
            .SelectMany(project => ApiReferenceWriter.PublicTypes(assemblies[project].GlobalNamespace))
            .Select(type => Problem(type, words, code, codeWords))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>The pages of <c>docs/</c> of a repository that a person reads to learn it: all of them but the API reference.</summary>
    public static IEnumerable<string> ReadPages(string root, ApiReferenceRepository repository)
    {
        var docs = Path.Combine(root, repository.Name, "docs");
        var reference = Path.Combine(root, repository.Name, ApiReferenceRepository.RelativePath);
        return Directory.EnumerateFiles(docs, "*.md", SearchOption.AllDirectories)
            .Where(f => !Path.GetFullPath(f).Equals(Path.GetFullPath(reference), StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(File.ReadAllText);
    }

    private static string? Problem(INamedTypeSymbol type, HashSet<string> words, string code, HashSet<string> codeWords)
    {
        if (ApiReferenceWriter.IsComponent(type) && !type.IsAbstract)
        {
            return Regex.IsMatch(code, $@"<{Regex.Escape(type.Name)}\b") ? null : $"{type.Name}: no example with <{type.Name}>";
        }
        var extensions = type.IsStatic
            ? type.GetMembers().OfType<IMethodSymbol>().Where(m => m.IsExtensionMethod && m.DeclaredAccessibility == Accessibility.Public).Select(m => m.Name).Distinct().ToList()
            : [];
        if (extensions.Count > 0)
        {
            return extensions.Any(codeWords.Contains) || words.Contains(type.Name) ? null : $"{type.Name}: no example that calls {string.Join(" or ", extensions.Take(3))}";
        }
        return words.Contains(type.Name) ? null : $"{type.Name}: not named on any page";
    }

    private static HashSet<string> Words(string text) => [.. Word().Matches(text).Select(m => m.Value)];

    [GeneratedRegex(@"\w+")]
    private static partial Regex Word();

    [GeneratedRegex(@"^(?<fence>`{3,}).*?^\k<fence>", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex CodeBlock();
}
