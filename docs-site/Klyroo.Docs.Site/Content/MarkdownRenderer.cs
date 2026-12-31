using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.Alerts;
using Markdig.Extensions.CustomContainers;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Renderers.Html.Inlines;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Klyroo.Docs.Site.Components.Signage;

namespace Klyroo.Docs.Site.Content;

/// <summary>A heading of a page: the <c>id</c> the renderer gave it, its text and its level (2 for an <c>h2</c>).</summary>
public sealed record MarkdownHeading(string Id, string Text, int Level);

/// <summary>What <see cref="MarkdownRenderer"/> makes of a Markdown text.</summary>
/// <param name="Html">The HTML of the page body.</param>
/// <param name="Headings">Every heading of the body, in document order.</param>
/// <param name="Text">The text of the page without markup, code included, on one line: what the search index is made of.</param>
/// <param name="Links">The pages the body links to (slugs, no fragment), for the check for broken links.</param>
/// <param name="Images">The local images the body shows, as paths below the web root without a query (the addresses of external images are not listed).</param>
/// <param name="Title">The text of the first <c>#</c> heading, or null when there is none. With <see cref="RenderOptions.TakeTitle"/> that heading is not in <paramref name="Html"/>.</param>
/// <param name="Summary">The text of the first paragraph of the body, without markup, or null when there is none.</param>
public sealed record RenderedMarkdown(string Html, IReadOnlyList<MarkdownHeading> Headings, string Text, IReadOnlyList<string> Links, IReadOnlyList<string> Images, string? Title = null, string? Summary = null);

/// <summary>Where a link written in Markdown leads once the site has decided: the address to write, and the page it is when it is one.</summary>
/// <param name="Url">The address to put in the page.</param>
/// <param name="Page">The slug of the page the address points at, or null when it is not a page of the site.</param>
public readonly record struct LinkTarget(string Url, string? Page = null);

/// <summary>What a documentation site asks of the renderer beyond the Markdown itself.</summary>
public sealed record RenderOptions
{
    /// <summary>Decides where each link of the body leads, instead of <see cref="ContentUrl.Rewrite"/>. It gets the address as written.</summary>
    public Func<string, LinkTarget>? ResolveLink { get; init; }

    /// <summary>Takes the first <c>#</c> heading out of the body (it is returned as <see cref="RenderedMarkdown.Title"/>), so the page has one <c>h1</c>, the one the layout writes.</summary>
    public bool TakeTitle { get; init; }

    /// <summary>Writes the body without the <c>id</c> of its headings: for a fragment shown on a page whose own headings use the same words.</summary>
    public bool StripHeadingIds { get; init; }
}

/// <summary>
/// Extra rules for Markdown that nobody of the team wrote (release notes, comments, anything fetched from another service). Pass it to
/// <see cref="MarkdownRenderer.Render(string, string, string, UntrustedMarkdown)"/>. On top of what the renderer always does (raw HTML is shown as text,
/// <see cref="ContentUrl.AllowedSchemes"/> only), it makes the output safe to put on a page next to other content:
/// <list type="bullet">
/// <item>A link must be absolute (<c>http</c>, <c>https</c> or <c>mailto</c>) or a <c>#fragment</c> of the body; a relative address would point into this site, so it loses its link.
///   An image must be <c>https</c>: <c>http</c>, relative and protocol-relative images are dropped (the alternative text stays).</item>
/// <item>Links get <c>rel="noopener noreferrer nofollow"</c> and no <c>target</c>; images get <c>loading="lazy"</c>, <c>decoding="async"</c> and
///   <c>referrerpolicy="no-referrer"</c>.</item>
/// <item>Every id the body creates (headings, footnotes) starts with <see cref="IdPrefix"/> and <c>#fragment</c> links follow, so a body cannot take the
///   id of an element of the page and two bodies on one page do not share ids.</item>
/// <item>Headings are not higher than <see cref="MinHeadingLevel"/>.</item>
/// <item><c>@user</c> and <c>#123</c> in running text become links built from <see cref="MentionUrlFormat"/> and <see cref="IssueUrlFormat"/>, never from the text itself.</item>
/// </list>
/// </summary>
/// <param name="IdPrefix">What every id of the body starts with, for example <c>rel-v1-2-0-</c>.</param>
/// <param name="MentionUrlFormat">The address of a user, with <c>{0}</c> for the name (<c>https://github.com/{0}</c>); null leaves <c>@user</c> as text.</param>
/// <param name="IssueUrlFormat">The address of an issue or pull request, with <c>{0}</c> for the number; null leaves <c>#123</c> as text.</param>
/// <param name="MinHeadingLevel">The level of the highest heading of the body (2 to 6): a body shown under an <c>h2</c> passes 3, so a <c>#</c> in it does not outrank the page's own headings. Lower headings are not moved up.</param>
/// <param name="AllowImages">False drops every image and keeps its alternative text: a picture loaded from an address that someone else chose tells that someone when and where the page was read, and can carry data out in its address.</param>
public sealed record UntrustedMarkdown(string IdPrefix, string? MentionUrlFormat = null, string? IssueUrlFormat = null, int MinHeadingLevel = 1, bool AllowImages = true);

/// <summary>
/// Renders Markdown to HTML with Markdig, for content that is shown to visitors.
/// <list type="bullet">
/// <item>Raw HTML is not rendered: it is shown as text (unless <c>allowRawHtml</c>, for content you alone can write).</item>
/// <item>Links and images keep to <see cref="ContentUrl.AllowedSchemes"/> and relative addresses. A link with another scheme loses its link and keeps its text.</item>
/// <item>Relative links are rewritten against the <c>&lt;base href&gt;</c> of the site, see <see cref="ContentUrl.Rewrite"/>, and <c>#fragment</c> links stay on the page.</item>
/// <item>Headings get ids (as GitHub does: lowercase, hyphens, <c>-1</c> for a repeat); code blocks are highlighted and carry a copy button; tables scroll
///   on their own; <c>::: tip</c> containers and <c>&gt; [!NOTE]</c> alerts become callouts.</item>
/// </list>
/// The extensions are listed one by one instead of Markdig's "advanced" set, which includes generic attributes (<c>{onclick=...}</c> would add HTML
/// attributes even with raw HTML off), media links (embeds iframes) and mathematics. Typographic replacement is left out too: it would turn
/// <c>---</c> into a long dash. The instance is thread safe.
/// </summary>
public sealed partial class MarkdownRenderer
{
    // Ids the page layout already uses: a heading called "Main" must not take the id of the main landmark.
    private static readonly HashSet<string> ReservedIds = [with(StringComparer.Ordinal), "main", "search"];

    private readonly MarkdownPipeline _pipeline;

    public MarkdownRenderer(bool allowRawHtml = false)
    {
        var builder = new MarkdownPipelineBuilder()
            .UsePipeTables()
            .UseTaskLists()
            .UseFootnotes()
            .UseDefinitionLists()
            .UseEmphasisExtras()
            .UseListExtras()
            .UseAutoLinks()
            .UseAlertBlocks()
            .UseCustomContainers()
            .UseAutoIdentifiers(AutoIdentifierOptions.GitHub);
        builder.Extensions.Add(new CalloutAndCodeExtension());
        if (!allowRawHtml)
        {
            builder.DisableHtml();
        }
        _pipeline = builder.Build();
    }

    /// <summary>
    /// Renders a page body.
    /// </summary>
    /// <param name="markdown">The Markdown, without its front matter.</param>
    /// <param name="sourceDirectory">The folder of the file, as slugs without a leading slash ("" for the root): relative links start from it.</param>
    /// <param name="pageHref">The address of the page, relative to the base: the target of <c>#fragment</c> links.</param>
    public RenderedMarkdown Render(string markdown, string sourceDirectory, string pageHref) =>
        Render(markdown, sourceDirectory, pageHref, null, null);

    /// <summary>Renders a body of a documentation site, with the links resolved by <paramref name="options"/>.</summary>
    public RenderedMarkdown Render(string markdown, string sourceDirectory, string pageHref, RenderOptions options) =>
        Render(markdown, sourceDirectory, pageHref, null, options);

    /// <summary>Renders a body that comes from outside the team, with the extra rules of <paramref name="untrusted"/>.</summary>
    /// <param name="markdown">The Markdown.</param>
    /// <param name="sourceDirectory">The folder of the file ("" when there is none).</param>
    /// <param name="pageHref">The address of the page that shows the body: the target of <c>#fragment</c> links. A feed passes an absolute one.</param>
    /// <param name="untrusted">The rules for content nobody of the team wrote, or null for a page of the site.</param>
    public RenderedMarkdown Render(string markdown, string sourceDirectory, string pageHref, UntrustedMarkdown? untrusted) =>
        Render(markdown, sourceDirectory, pageHref, untrusted, null);

    private RenderedMarkdown Render(string markdown, string sourceDirectory, string pageHref, UntrustedMarkdown? untrusted, RenderOptions? options)
    {
        var document = Markdown.Parse(markdown, _pipeline);
        string? title = null;
        string? summary = document.OfType<ParagraphBlock>().FirstOrDefault() is { Inline: { } firstInline } ? InlineText(firstInline) : null;
        if (summary is { Length: 0 })
        {
            summary = null;
        }
        if (document.Descendants<HeadingBlock>().FirstOrDefault(h => h.Level == 1) is { } first)
        {
            title = first.Inline is null ? null : InlineText(first.Inline);
            if (options is { TakeTitle: true })
            {
                // The ids of the other headings were made with this one in the document, as on GitHub: removing it afterwards leaves them as they are.
                first.Parent!.Remove(first);
            }
        }
        if (untrusted is not null)
        {
            LinkReferences(document, untrusted);
        }
        MarkProseColumns(document);
        var links = new List<string>();
        var images = new List<string>();

        // A heading that took an id the layout uses ("main") gets another one, and that one must not be the id of another heading ("main-section" is a
        // heading too): every id of the page is known before one is changed.
        var headingBlocks = document.Descendants<HeadingBlock>().ToList();
        var used = new HashSet<string>(headingBlocks.Select(h => h.GetAttributes().Id).OfType<string>(), StringComparer.Ordinal);
        var headings = new List<MarkdownHeading>();
        foreach (var heading in headingBlocks)
        {
            if (untrusted is not null && heading.Level < untrusted.MinHeadingLevel)
            {
                heading.Level = Math.Min(6, untrusted.MinHeadingLevel);
            }
            var attributes = heading.GetAttributes();
            if (untrusted is null && attributes.Id is { } id && ReservedIds.Contains(id))
            {
                var renamed = id + "-section";
                for (var n = 1; used.Contains(renamed); n++)
                {
                    renamed = $"{id}-section-{n}";
                }
                used.Add(renamed);
                attributes.Id = renamed;
            }
            if (untrusted is not null && attributes.Id is not null)
            {
                attributes.Id = untrusted.IdPrefix + attributes.Id;
            }
            if (attributes.Id is not null)
            {
                headings.Add(new MarkdownHeading(attributes.Id, heading.Inline is null ? "" : InlineText(heading.Inline), heading.Level));
            }
        }

        foreach (var link in document.Descendants<LinkInline>().ToList())
        {
            if (!ContentUrl.IsAllowed(link.Url) || (untrusted is not null && !IsRemote(link, untrusted)))
            {
                // Keep what the reader would have seen: the text of a link, the alt text of an image. The address is gone.
                link.ReplaceBy(new ContainerInline(), copyChildren: true);
                continue;
            }
            if (link.Url is { Length: > 0 } url)
            {
                string? page;
                if (options?.ResolveLink is { } resolve)
                {
                    var target = resolve(url);
                    link.Url = target.Url;
                    page = target.Page;
                }
                else
                {
                    link.Url = ContentUrl.Rewrite(url, sourceDirectory, out page);
                }
                if (page is not null && !link.IsImage)
                {
                    links.Add(page);
                }
                if (link.IsImage && !ContentUrl.IsExternal(url) && link.Url is { Length: > 0 } image && image[0] != '#')
                {
                    // Local images are served from the web root, not from the content folder: the site checks that the file is there.
                    images.Add(image.Split('?', '#')[0]);
                }
                if (ContentUrl.IsExternal(link.Url) && !link.IsImage)
                {
                    link.GetAttributes().AddProperty("rel", untrusted is null ? "noopener noreferrer" : "noopener noreferrer nofollow");
                }
                if (link.IsImage)
                {
                    var imageAttributes = link.GetAttributes();
                    imageAttributes.AddProperty("loading", "lazy");
                    imageAttributes.AddProperty("decoding", "async");
                    if (untrusted is not null || ContentUrl.IsExternal(link.Url))
                    {
                        imageAttributes.AddProperty("referrerpolicy", "no-referrer");
                    }
                }
            }
        }
        foreach (var auto in document.Descendants<AutolinkInline>().ToList())
        {
            if (!ContentUrl.IsAllowed(auto.Url) || (untrusted is not null && !ContentUrl.HasScheme(auto.Url, "http", "https", "mailto")))
            {
                auto.ReplaceBy(new LiteralInline(auto.Url), copyChildren: false);
            }
            else if (untrusted is not null)
            {
                auto.GetAttributes().AddProperty("rel", "noopener noreferrer nofollow");
            }
        }

        var html = Markdown.ToHtml(document, _pipeline);
        // Footnote links are "#fn:1". Below a <base href> a bare fragment leaves the page, so each one gets the address of its page. Text that looks
        // like this cannot come from the content: a quote in text is encoded.
        html = html.Replace("href=\"#", $"href=\"{WebUtility.HtmlEncode(pageHref)}#{(untrusted is null ? "" : WebUtility.HtmlEncode(untrusted.IdPrefix))}", StringComparison.Ordinal);
        if (untrusted is not null)
        {
            // Footnote ids, like the headings above, must not be the ids of another body or of the page.
            html = html.Replace("id=\"fn", $"id=\"{WebUtility.HtmlEncode(untrusted.IdPrefix)}fn", StringComparison.Ordinal);
        }
        // A wide table scrolls inside its own box, and the box can be reached with the keyboard.
        // Each box is a region with a name of its own (landmarks must be told apart).
        // A table whose header cells are all empty (a table written only to lay out rows) gets no header band.
        html = EmptyHeader().Replace(html, "");
        var tables = 0;
        html = TableStart().Replace(html, _ => $"<div class=\"table-scroll\" tabindex=\"0\" role=\"region\" aria-label=\"Table {++tables}\"><table")
            .Replace("</table>", "</table></div>", StringComparison.Ordinal);

        var text = Whitespace().Replace(PlainText(document), " ").Trim();
        if (untrusted is null && options is not { StripHeadingIds: true })
        {
            // A link to the heading itself, empty: the stylesheet draws its icon, so a page of thousands of types does not carry thousands of images.
            html = SectionHeading().Replace(html, match =>
            {
                var label = WebUtility.HtmlEncode(WebUtility.HtmlDecode(Tags().Replace(match.Groups["text"].Value, "")).Trim());
                return $"<h{match.Groups["level"].Value} id=\"{match.Groups["id"].Value}\">{match.Groups["text"].Value}<a class=\"heading-anchor\" href=\"{WebUtility.HtmlEncode(pageHref)}#{match.Groups["id"].Value}\" aria-label=\"Link to {label}\"></a></h{match.Groups["level"].Value}>";
            });
        }
        if (options is { StripHeadingIds: true })
        {
            html = HeadingId().Replace(html, "<$1>");
        }
        return new RenderedMarkdown(html, headings, text, links, images, title, summary);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"<thead>\s*<tr>(?:\s*<th(?:\s[^>]*)?>\s*</th>)+\s*</tr>\s*</thead>\s*")]
    private static partial Regex EmptyHeader();

    [GeneratedRegex("""<(h[1-6]) id="[^"]*">""")]
    private static partial Regex HeadingId();

    [GeneratedRegex("""<h(?<level>[2-4]) id="(?<id>[^"]+)">(?<text>.*?)</h\k<level>>""", RegexOptions.Singleline)]
    private static partial Regex SectionHeading();

    [GeneratedRegex("<table")]
    private static partial Regex TableStart();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    // @user and #123 in running text. The lookbehind keeps an e-mail address ("a@b.com"), a path ("owner/repo#1") and a word ("C#12") out of it.
    [GeneratedRegex(@"(?<![\w@/&.])@([A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38})(?![\w@-])|(?<![\w/&#])#([0-9]{1,9})(?![\w#])")]
    private static partial Regex Reference();

    // Whether a link or an image may stay in a body from outside: an absolute address, a #fragment of the body, an https image.
    private static bool IsRemote(LinkInline link, UntrustedMarkdown untrusted)
    {
        var url = link.Url;
        if (link.IsImage)
        {
            return untrusted.AllowImages && ContentUrl.HasScheme(url, "https");
        }
        return !string.IsNullOrEmpty(url) && (ContentUrl.HasScheme(url, "http", "https", "mailto") || url.TrimStart().StartsWith('#'));
    }

    // Turns "@user" and "#123" of the text (not of code, not of a link) into links, in the tree: the text goes through the renderer's encoding like any other.
    private static void LinkReferences(MarkdownDocument document, UntrustedMarkdown untrusted)
    {
        if (untrusted.MentionUrlFormat is null && untrusted.IssueUrlFormat is null)
        {
            return;
        }
        foreach (var literal in document.Descendants<LiteralInline>().ToList())
        {
            if (literal.Parent is null || literal.FirstParentOfType<LinkInline>() is not null || literal.FirstParentOfType<AutolinkInline>() is not null)
            {
                continue;
            }
            var text = literal.Content.ToString();
            var matches = Reference().Matches(text);
            if (matches.Count == 0)
            {
                continue;
            }
            var replacement = new ContainerInline();
            var position = 0;
            foreach (Match match in matches)
            {
                var mention = match.Groups[1].Success;
                var format = mention ? untrusted.MentionUrlFormat : untrusted.IssueUrlFormat;
                if (format is null)
                {
                    continue;
                }
                if (match.Index > position)
                {
                    replacement.AppendChild(new LiteralInline(text[position..match.Index]));
                }
                var name = mention ? match.Groups[1].Value : match.Groups[2].Value;
                var link = new LinkInline(string.Format(System.Globalization.CultureInfo.InvariantCulture, format, name), string.Empty);
                link.AppendChild(new LiteralInline(match.Value));
                replacement.AppendChild(link);
                position = match.Index + match.Length;
            }
            if (position == 0)
            {
                continue;
            }
            if (position < text.Length)
            {
                replacement.AppendChild(new LiteralInline(text[position..]));
            }
            literal.ReplaceBy(replacement, copyChildren: false);
        }
    }

    // A column whose cells hold sentences (more than ProseColumnLength characters in one of them) gets class "col-prose" on every cell: the stylesheet gives it a width
    // to read in, and the table scrolls instead of squeezing the sentences into a strip next to short cells.
    private const int ProseColumnLength = 48;

    private static void MarkProseColumns(MarkdownDocument document)
    {
        foreach (var table in document.Descendants<Markdig.Extensions.Tables.Table>())
        {
            var rows = table.OfType<TableRow>().ToList();
            var longest = new Dictionary<int, int>();
            foreach (var row in rows)
            {
                for (var column = 0; column < row.Count; column++)
                {
                    var length = row[column] is TableCell cell
                        ? cell.Descendants<LeafBlock>().Sum(b => b.Inline is { } inline ? InlineText(inline).Length : 0)
                        : 0;
                    longest[column] = Math.Max(longest.GetValueOrDefault(column), length);
                }
            }
            foreach (var row in rows)
            {
                for (var column = 0; column < row.Count; column++)
                {
                    if (row[column] is TableCell cell && longest[column] > ProseColumnLength)
                    {
                        cell.GetAttributes().AddClass("col-prose");
                    }
                }
            }
        }
    }

    private static string InlineText(ContainerInline container)
    {
        var text = new StringBuilder();
        foreach (var inline in container.Descendants())
        {
            switch (inline)
            {
                case LiteralInline literal:
                    text.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    text.Append(code.Content);
                    break;
                case HtmlEntityInline entity:
                    text.Append(entity.Transcoded.ToString());
                    break;
                case LineBreakInline:
                    text.Append(' ');
                    break;
            }
        }
        return text.ToString().Trim();
    }

    private static string PlainText(MarkdownDocument document)
    {
        var text = new StringBuilder();
        foreach (var block in document.Descendants<LeafBlock>())
        {
            if (block is CodeBlock code)
            {
                text.Append(code.Lines.ToString()).Append(' ');
            }
            else if (block.Inline is not null)
            {
                text.Append(InlineText(block.Inline)).Append(' ');
            }
        }
        return text.ToString();
    }

    /// <summary>Callouts and code blocks are written by the page, not by Markdig, to give them the markup the stylesheet and the copy script expect.</summary>
    private sealed class CalloutAndCodeExtension : IMarkdownExtension
    {
        public void Setup(MarkdownPipelineBuilder pipeline)
        {
        }

        public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
        {
            if (renderer is HtmlRenderer html)
            {
                html.ObjectRenderers.Replace<CodeBlockRenderer>(new HighlightedCodeRenderer());
                html.ObjectRenderers.Replace<CodeInlineRenderer>(new BreakableCodeRenderer());
                html.ObjectRenderers.Replace<HtmlTaskListRenderer>(new TaskBoxRenderer());
                html.ObjectRenderers.Replace<AlertBlockRenderer>(new AlertRenderer());
                html.ObjectRenderers.Replace<HtmlCustomContainerRenderer>(new ContainerRenderer());
            }
        }
    }

    private static readonly Dictionary<string, (string Title, string Color)> Callouts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["note"] = ("Note", "info"),
        ["info"] = ("Note", "info"),
        ["tip"] = ("Tip", "success"),
        ["important"] = ("Important", "primary"),
        ["warning"] = ("Warning", "warning"),
        ["caution"] = ("Caution", "error"),
        ["danger"] = ("Caution", "error"),
    };

    private static void WriteCalloutStart(HtmlRenderer renderer, string kind, string title)
    {
        var (_, color) = Callouts[kind];
        renderer.Write($"<div class=\"callout\" role=\"note\" data-callout=\"{kind.ToLowerInvariant()}\" data-color=\"{color}\">");
        renderer.Write($"<p class=\"callout-title\">{WebUtility.HtmlEncode(title)}</p>");
    }

    private sealed class AlertRenderer : HtmlObjectRenderer<AlertBlock>
    {
        protected override void Write(HtmlRenderer renderer, AlertBlock block)
        {
            var kind = block.Kind.ToString();
            if (!Callouts.TryGetValue(kind, out var known))
            {
                renderer.Write("<div>");
                renderer.WriteChildren(block);
                renderer.Write("</div>");
                return;
            }
            WriteCalloutStart(renderer, kind, known.Title);
            renderer.WriteChildren(block);
            renderer.Write("</div>");
        }
    }

    private sealed class ContainerRenderer : HtmlObjectRenderer<CustomContainer>
    {
        protected override void Write(HtmlRenderer renderer, CustomContainer block)
        {
            var kind = block.Info ?? "";
            if (!Callouts.TryGetValue(kind, out var known))
            {
                renderer.Write("<div>");
                renderer.WriteChildren(block);
                renderer.Write("</div>");
                return;
            }
            // "::: tip Before you start" names the callout; without a name it is called after its kind.
            var title = string.IsNullOrWhiteSpace(block.Arguments) ? known.Title : block.Arguments.Trim();
            WriteCalloutStart(renderer, kind, title);
            renderer.WriteChildren(block);
            renderer.Write("</div>");
        }
    }

    // The box of a task list item is a disabled checkbox. Markdig gives it no label, so the text of its item (not the items nested in it, which are other
    // blocks) names it.
    private sealed class TaskBoxRenderer : HtmlObjectRenderer<TaskList>
    {
        protected override void Write(HtmlRenderer renderer, TaskList box)
        {
            var label = box.Parent?.ParentBlock?.Inline is { } inline ? InlineText(inline) : "";
            renderer.Write($"<input aria-label=\"{WebUtility.HtmlEncode(label)}\" disabled=\"disabled\" type=\"checkbox\"{(box.Checked ? " checked=\"checked\"" : "")} />");
        }
    }

    // Inline code wraps between the words of an identifier (Klyroo.Table.<wbr>Core, IReadOnly<wbr>List<wbr><T>), never inside one: the same pieces as the table of contents.
    private sealed class BreakableCodeRenderer : HtmlObjectRenderer<CodeInline>
    {
        protected override void Write(HtmlRenderer renderer, CodeInline code)
        {
            renderer.Write("<code").WriteAttributes(code).Write('>');
            var pieces = NameBreaks.SplitCode(code.Content.ToString());
            for (var i = 0; i < pieces.Count; i++)
            {
                if (i > 0)
                {
                    renderer.Write("<wbr>");
                }
                if (renderer.EnableHtmlEscape)
                {
                    renderer.WriteEscape(pieces[i]);
                }
                else
                {
                    renderer.Write(pieces[i]);
                }
            }
            renderer.Write("</code>");
        }
    }

    private sealed class HighlightedCodeRenderer : HtmlObjectRenderer<CodeBlock>
    {
        protected override void Write(HtmlRenderer renderer, CodeBlock block)
        {
            var code = block.Lines.ToString().TrimEnd('\n', '\r');
            var fence = block as FencedCodeBlock;
            var language = fence?.Info is { Length: > 0 } text ? text.Split([' ', '\t', '{'], 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() : null;
            // Markdig splits the info string at the first space: the rest (title="Program.cs") is the arguments.
            var info = fence is null ? null : $"{fence.Info} {fence.Arguments}";
            // demo="ButtonExample" in the info string puts the marker of a live example before the block: the page (Article.razor) renders the component there.
            // icons="icons/lucide.json" is the gallery of an icon set of the repository: the page draws it, and the content of the fence is what GitHub shows.
            if (info is not null && Demos.IconsMarker(info) is { } gallery)
            {
                renderer.Write(gallery);
                return;
            }
            // charts="lines" is a family of the chart gallery, and charts="themes" the bar that picks their theme.
            if (info is not null && Demos.ChartsMarker(info) is { } charts)
            {
                renderer.Write(charts);
                return;
            }
            if (info is not null && Demos.Marker(info) is { } marker) renderer.Write(marker);
            // plot="PlotLineMoving" draws a chart of the gallery above the code of a guide.
            if (info is not null && Demos.PlotMarker(info) is { } plot) renderer.Write(plot);
            renderer.Write(CodeBlockHtml.Render(code, language, info));
        }
    }
}
