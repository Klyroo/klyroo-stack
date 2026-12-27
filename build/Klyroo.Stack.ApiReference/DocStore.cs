using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace Klyroo.Stack.ApiReference;

/// <summary>
/// The XML documentation of the assemblies of a compilation, read from the <c>.xml</c> file next to each assembly the first
/// time one of its members is asked for, and the summaries rendered as one line of Markdown.
/// </summary>
public sealed partial class DocStore(Compilation compilation, Func<IAssemblySymbol, string?> xmlFile)
{
    private readonly Dictionary<IAssemblySymbol, Dictionary<string, XElement>> _files = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// The summary of a symbol as one line of Markdown: code in backticks, references by their short name, paragraphs and list
    /// items joined by a space. <c>inheritdoc</c> takes the summary of the member it names, or else of the member the symbol
    /// overrides or implements, or of the base type. Empty when the symbol has no summary.
    /// </summary>
    public string Summary(ISymbol symbol) => Summary(symbol, 0);

    /// <summary>Whether the documentation of a symbol has a summary of its own, not only <c>inheritdoc</c>.</summary>
    public bool HasOwnSummary(ISymbol symbol) => Member(symbol)?.Element("summary") is { } summary && summary.Element("inheritdoc") is null;

    private string Summary(ISymbol symbol, int depth)
    {
        if (depth > 8) return "";
        var member = Member(symbol);
        if (member is null) return "";
        var summary = member.Element("summary");
        var inherit = member.Element("inheritdoc");
        if (summary is null && inherit is not null)
        {
            var source = inherit.Attribute("cref")?.Value is { } cref
                ? DocumentationCommentId.GetFirstSymbolForDeclarationId(cref, compilation)
                : Inherited(symbol);
            return source is null ? "" : Summary(source, depth + 1);
        }
        if (summary is null) return "";
        if (summary.Element("inheritdoc") is { } nested && summary.Nodes().All(n => n == nested || n is XText { Value: var t } && string.IsNullOrWhiteSpace(t)))
        {
            var source = nested.Attribute("cref")?.Value is { } cref ? DocumentationCommentId.GetFirstSymbolForDeclarationId(cref, compilation) : Inherited(symbol);
            return source is null ? "" : Summary(source, depth + 1);
        }
        return Render(summary);
    }

    /// <summary>The <c>member</c> element of a symbol, or null when its assembly has no documentation for it.</summary>
    private XElement? Member(ISymbol symbol)
    {
        if (symbol.ContainingAssembly is not { } assembly || symbol.GetDocumentationCommentId() is not { } id) return null;
        if (!_files.TryGetValue(assembly, out var members))
        {
            members = new Dictionary<string, XElement>(StringComparer.Ordinal);
            if (xmlFile(assembly) is { } path && File.Exists(path))
            {
                var document = XDocument.Load(path, LoadOptions.PreserveWhitespace);
                foreach (var element in document.Descendants("member"))
                {
                    if (element.Attribute("name")?.Value is { } name) members.TryAdd(name, element);
                }
            }
            _files[assembly] = members;
        }
        return members.GetValueOrDefault(id);
    }

    /// <summary>The symbol whose documentation <c>&lt;inheritdoc/&gt;</c> without a <c>cref</c> stands for.</summary>
    private static ISymbol? Inherited(ISymbol symbol)
    {
        switch (symbol)
        {
            case INamedTypeSymbol type:
                return type.BaseType is { SpecialType: not SpecialType.System_Object } baseType ? baseType.OriginalDefinition : type.Interfaces.FirstOrDefault()?.OriginalDefinition;
            case IMethodSymbol { OverriddenMethod: { } overridden }:
                return overridden.OriginalDefinition;
            case IPropertySymbol { OverriddenProperty: { } overridden }:
                return overridden.OriginalDefinition;
            case IEventSymbol { OverriddenEvent: { } overridden }:
                return overridden.OriginalDefinition;
        }
        if (symbol.ContainingType is not { } containing) return null;
        foreach (var contract in containing.AllInterfaces)
        {
            foreach (var member in contract.GetMembers(symbol.Name))
            {
                if (SymbolEqualityComparer.Default.Equals(containing.FindImplementationForInterfaceMember(member), symbol)) return member.OriginalDefinition;
            }
        }
        return null;
    }

    /// <summary>Renders the content of a documentation element as one line of Markdown.</summary>
    public static string Render(XElement element)
    {
        var text = new StringBuilder();
        Append(text, element);
        return Whitespace().Replace(text.ToString(), " ").Trim();
    }

    private static void Append(StringBuilder text, XElement element)
    {
        foreach (var node in element.Nodes())
        {
            switch (node)
            {
                case XText t:
                    text.Append(t.Value);
                    break;
                case XElement e:
                    AppendElement(text, e);
                    break;
            }
        }
    }

    private static void AppendElement(StringBuilder text, XElement e)
    {
        switch (e.Name.LocalName)
        {
            case "c":
            case "code":
                text.Append(Code(Whitespace().Replace(e.Value, " ").Trim()));
                break;
            case "see":
            case "seealso":
                if (e.Attribute("langword")?.Value is { } word) text.Append(Code(word));
                else if (!e.IsEmpty && e.Value.Trim().Length > 0) Append(text, e);
                else if (e.Attribute("cref")?.Value is { } cref) text.Append(Code(ShortName(cref)));
                else if (e.Attribute("href")?.Value is { } href) text.Append('<').Append(href).Append('>');
                break;
            case "paramref":
            case "typeparamref":
                text.Append(Code(e.Attribute("name")?.Value ?? ""));
                break;
            case "para":
            case "br":
                text.Append(' ');
                Append(text, e);
                text.Append(' ');
                break;
            case "item":
                text.Append(' ');
                Append(text, e);
                text.Append(' ');
                break;
            case "term":
                Append(text, e);
                text.Append(": ");
                break;
            default:
                Append(text, e);
                break;
        }
    }

    private static string Code(string code) => code.Contains('`') ? $"`` {code} ``" : $"`{code}`";

    /// <summary>
    /// The short name of a documentation ID: the type name for a type (<c>T:Klyroo.UI.KlySelectItem`1</c> is <c>KlySelectItem</c>),
    /// the type and the member name for a member (<c>M:Klyroo.UI.KlyDates.Format(System.DateTimeOffset)</c> is <c>KlyDates.Format</c>).
    /// </summary>
    public static string ShortName(string cref)
    {
        var colon = cref.IndexOf(':');
        var kind = colon == 1 ? cref[0] : '!';
        var name = colon >= 0 ? cref[(colon + 1)..] : cref;
        var parenthesis = name.IndexOf('(');
        if (parenthesis >= 0) name = name[..parenthesis];
        name = Arity().Replace(name, "");
        var parts = name.Split('.');
        if (parts.Length >= 2 && parts[^1] == "#ctor") return parts[^2];
        return kind is 'T' or 'N' or 'E' || parts.Length < 2 ? parts[^1] : parts[^2] + "." + parts[^1];
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"``?\d+")]
    private static partial Regex Arity();
}
