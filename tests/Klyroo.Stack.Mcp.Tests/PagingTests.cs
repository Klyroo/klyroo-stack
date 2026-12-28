using System.Text;
using System.Text.RegularExpressions;
using ModelContextProtocol;

namespace Klyroo.Stack.Mcp.Tests;

/// <summary>The long answers of get-component and get-documentation-page come in pages, with a note that says where to continue.</summary>
public sealed partial class PagingTests
{
    [GeneratedRegex(@"\[Truncated: characters (\d+) to (\d+) of (\d+)\. Call again with offset=(\d+) for the rest\.\]$")]
    private static partial Regex Note();

    // Reads every page of an answer, as a client following the notes does.
    private static string ReadAll(Func<int, string> call, out int pages)
    {
        var text = new StringBuilder();
        var offset = 0;
        pages = 0;
        while (true)
        {
            var page = call(offset);
            pages++;
            var note = Note().Match(page);
            if (!note.Success) return text.Append(page).ToString();
            Assert.True(pages < 1000, "the notes never end");
            var next = int.Parse(note.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(next > offset);
            // The note follows the text after a blank line.
            Assert.EndsWith("\n\n", page[..note.Index]);
            text.Append(page[..(note.Index - 2)]);
            offset = next;
        }
    }

    [Fact]
    public void A_component_page_read_in_pages_is_the_whole_page()
    {
        var whole = TestSupport.Tools.GetComponent("Button");
        Assert.DoesNotContain("[Truncated", whole);

        var read = ReadAll(offset => TestSupport.Tools.GetComponent("Button", maxChars: 700, offset: offset), out var pages);

        Assert.Equal(whole, read);
        Assert.True(pages > 2);
    }

    [Fact]
    public void A_guide_read_in_pages_is_the_whole_guide_and_each_page_respects_the_limit()
    {
        var whole = TestSupport.Tools.GetDocumentationPage("/docs/theming");

        var first = TestSupport.Tools.GetDocumentationPage("/docs/theming", maxChars: 1000);
        var note = Note().Match(first);
        Assert.True(note.Success, "the first page ends with a note");
        Assert.True(note.Index - 2 <= 1000);
        Assert.Equal(whole.Length.ToString(System.Globalization.CultureInfo.InvariantCulture), note.Groups[3].Value);

        Assert.Equal(whole, ReadAll(offset => TestSupport.Tools.GetDocumentationPage("/docs/theming", maxChars: 1000, offset: offset), out _));
    }

    [Fact]
    public void The_default_limit_caps_a_page_and_says_so()
    {
        var page = TestSupport.Tools.GetComponent("Button", sections: "usage,examples,api,theme");

        Assert.True(page.Length <= DocsTools.DefaultMaxChars + 200);
        Assert.True(Note().IsMatch(page) || page.Length <= DocsTools.DefaultMaxChars);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, -1)]
    [InlineData(100, 100_000_000)]
    public void A_bad_limit_or_offset_is_an_error_that_says_the_bounds(int maxChars, int offset)
    {
        var error = Assert.Throws<McpException>(() => TestSupport.Tools.GetDocumentationPage("/docs/theming", maxChars: maxChars, offset: offset));
        Assert.Matches("maxChars|offset", error.Message);
    }
}
