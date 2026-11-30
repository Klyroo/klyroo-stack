using Klyroo.Stack.Mcp.Markdown;
using Klyroo.Stack.Mcp.Model;

namespace Klyroo.Stack.BundleGenerator;

/// <summary>Writes the component pages into the <c>docs/</c> folder of klyroo-ui and keeps the generated part of its <c>site.yml</c> in step.</summary>
public static class ComponentPagesWriter
{
    public static void Write(DocsBundle bundle, string? package, string docs)
    {
        var folder = Path.Combine(docs, ComponentPages.Folder);
        Directory.CreateDirectory(folder);

        var pages = ComponentPages.Render(bundle, package);
        foreach (var (relative, text) in pages)
        {
            File.WriteAllText(Path.Combine(docs, relative.Replace('/', Path.DirectorySeparatorChar)), text);
        }

        // A component that left the catalog leaves its page behind otherwise.
        foreach (var file in Directory.EnumerateFiles(folder, "*.md"))
        {
            if (!pages.ContainsKey($"{ComponentPages.Folder}/{Path.GetFileName(file)}")) File.Delete(file);
        }

        var siteYml = Path.Combine(docs, "site.yml");
        File.WriteAllText(siteYml, WithNavigation(File.ReadAllText(siteYml), ComponentPages.Navigation(bundle, package)));
        Console.WriteLine($"component pages: {pages.Count - 1} components and the index -> {docs}");
    }

    /// <summary>The text of site.yml with what lies between the two markers replaced by <paramref name="navigation"/>.</summary>
    public static string WithNavigation(string siteYml, string navigation)
    {
        var text = siteYml.Replace("\r\n", "\n");
        var begin = text.IndexOf(ComponentPages.NavBegin, StringComparison.Ordinal);
        var end = text.IndexOf(ComponentPages.NavEnd, StringComparison.Ordinal);
        if (begin < 0 || end < begin)
        {
            throw new InvalidOperationException($"docs/site.yml needs the lines '{ComponentPages.NavBegin}' and '{ComponentPages.NavEnd}' in the nav list, where the generated groups go.");
        }
        var afterBegin = text.IndexOf('\n', begin) + 1;
        return text[..afterBegin] + navigation + text[end..];
    }
}
