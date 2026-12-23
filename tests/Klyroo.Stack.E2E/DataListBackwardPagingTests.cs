namespace Klyroo.Stack.E2E;

/// <summary>
/// Backward cursor paging (<c>BackwardPaging</c>) on <c>/components/data-list-cursor</c>: a list opened in the middle (a shared link) offers "Previous page", which loads
/// the rows before its first one and writes the cursor to go back from in the URL (<c>back.cb</c>); a static page links it.
/// </summary>
public class DataListBackwardPagingTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private const string Slug = "data-list-cursor";

    private ILocator List => Page.GetByTestId("list-cursor-back");
    private ILocator Rows => List.Locator("tbody tr[data-slot=row]");
    private ILocator Loader => List.Locator("[data-slot=infinite-loader]");

    private async Task ExpectInvoices(int first, int last)
    {
        await Assertions.Expect(Rows).ToHaveCountAsync(last - first + 1);
        await Assertions.Expect(Rows.First.Locator("td").First).ToHaveTextAsync(first.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assertions.Expect(Rows.Last.Locator("td").First).ToHaveTextAsync(last.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Previous_page_loads_the_rows_before_the_first_one_and_writes_its_cursor_in_the_URL(string mode)
    {
        await Open(mode, Slug);
        await ExpectInvoices(1, 10);
        // At the start there is nothing before.
        await Assertions.Expect(Loader.Locator("[data-slot=cursor-previous]")).ToHaveCountAsync(0);

        await List.GetByTestId("list-cursor-back-jump").ClickAsync();
        await WaitForQuery("?back.c=30");
        await ExpectInvoices(31, 40);

        var previous = Loader.GetByRole(AriaRole.Button, new() { Name = "Previous page" });
        await previous.ClickAsync();
        await WaitForQuery("?back.cb=31");
        await ExpectInvoices(21, 30);

        // Load more still goes forward from the last row.
        await Loader.GetByRole(AriaRole.Button, new() { Name = "Load more" }).ClickAsync();
        await ExpectInvoices(21, 40);

        // Back to the first page: nothing before it any more.
        await previous.ClickAsync();
        await WaitForQuery("?back.cb=21");
        await ExpectInvoices(11, 20);
        await previous.ClickAsync();
        await WaitForQuery("?back.cb=11");
        await ExpectInvoices(1, 10);
        await Assertions.Expect(previous).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_static_page_links_the_previous_page_and_the_start()
    {
        await Open("ssr", Slug, "?back.c=30");
        await ExpectInvoices(31, 40);

        var previous = Loader.Locator("a[data-slot=cursor-previous]");
        await Assertions.Expect(previous).ToHaveTextAsync("Previous page");
        await Assertions.Expect(previous).ToHaveAttributeAsync("href", "/ssr/components/data-list-cursor?back.cb=31");
        await Assertions.Expect(Loader.Locator("a[data-slot=load-more-trigger]")).ToHaveAttributeAsync("href", "/ssr/components/data-list-cursor?back.c=40");
        await Assertions.Expect(Loader.Locator("a[data-slot=cursor-reset]")).ToHaveAttributeAsync("href", "/ssr/components/data-list-cursor");

        await previous.ClickAsync();
        await WaitForQuery("?back.cb=31");
        await ExpectInvoices(21, 30);
        await Assertions.Expect(Loader.Locator("a[data-slot=cursor-previous]")).ToHaveAttributeAsync("href", "/ssr/components/data-list-cursor?back.cb=21");
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_list_opened_in_the_middle_has_no_accessibility_violations(string mode)
    {
        await Open(mode, Slug, "?back.c=30");
        await ExpectInvoices(31, 40);
        await Assertions.Expect(Loader.GetByRole(AriaRole.Button, new() { Name = "Previous page" })).ToBeVisibleAsync();

        await AssertNoAccessibilityViolations();
    }
}
