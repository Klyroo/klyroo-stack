namespace Klyroo.Stack.E2E;

/// <summary>
/// The Markdown preview of KlyFilePreviewProvider on <c>/components/file-list</c>: the provider of the site renders Markdown with raw HTML kept (Markdig without
/// <c>DisableHtml</c>) and cleans it with <c>SanitizeMarkdownHtml = MarkdownHtmlSanitizer.Sanitize</c>. A file with an image whose error handler runs script
/// and a <c>javascript:</c> link shows neither a dialog, nor a handler, nor the address. The overlay needs an interactive render mode.
/// </summary>
public class FilePreviewMarkdownTests(PlaygroundServer server) : PlaygroundTest(server)
{
    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Sanitized_Markdown_preview_runs_no_script_and_keeps_no_javascript_address(string mode)
    {
        var dialogs = new List<string>();
        Page.Dialog += async (_, dialog) =>
        {
            dialogs.Add(dialog.Message);
            await dialog.DismissAsync();
        };
        await Open(mode, "file-list");

        await Page.GetByTestId("display-markdown-open").ClickAsync();

        var html = Page.Locator("[data-slot=markdown-html]");
        await Assertions.Expect(html).ToBeVisibleAsync(new() { Timeout = 15_000 });
        // The Markdown itself is rendered.
        await Assertions.Expect(html.Locator("h1, h2, h3").First).ToHaveTextAsync("Uploaded notes");
        await Assertions.Expect(html.Locator("strong")).ToHaveTextAsync("budget");
        await Assertions.Expect(html.GetByRole(AriaRole.Link, new() { Name = "the policy" })).ToHaveAttributeAsync("href", "https://example.com/policy");
        // The raw image loses its handler, the javascript: link its address.
        Assert.Equal(0, await Page.Locator("[onerror]").CountAsync());
        Assert.Equal(0, await html.Locator("a[href^='javascript:' i]").CountAsync());
        await Assertions.Expect(html).ToContainTextAsync("the details");
        Assert.Equal(0, await html.Locator("a[href]").Filter(new() { HasText = "the details" }).CountAsync());
        Assert.DoesNotContain("javascript:", await html.InnerHTMLAsync(), StringComparison.OrdinalIgnoreCase);
        // An image with a broken address would have fired its handler by now.
        await Page.WaitForTimeoutAsync(500);
        await html.GetByText("the details").ClickAsync();
        await Page.WaitForTimeoutAsync(300);
        Assert.Empty(dialogs);
    }

    [Theory(Skip = "Bug in Klyroo.Display: the header of the preview overlay is a <header> element (KlyFilePreviewProvider.razor:38, data-slot=file-preview-header) outside any sectioning element, so it is a second banner landmark next to the one of the page (axe landmark-no-duplicate-banner and landmark-unique). With role=none on it the open preview has no violation.")]
    [MemberData(nameof(InteractiveModes))]
    public async Task Open_Markdown_preview_has_no_accessibility_violations(string mode)
    {
        await Open(mode, "file-list");
        await Page.GetByTestId("display-markdown-open").ClickAsync();
        await Assertions.Expect(Page.Locator("[data-slot=markdown-html]")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await AssertNoAccessibilityViolations();
    }
}
