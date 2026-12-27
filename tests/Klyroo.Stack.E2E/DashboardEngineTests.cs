namespace Klyroo.Stack.E2E;

/// <summary>
/// Blocks of Klyroo.Dashboard: <c>KlyDashboardTable</c> with <c>PageSize</c> on <c>/components/dashboard-engine-table</c>, and <c>RenderKey</c> and the compact
/// numbers of the locale on <c>/components/dashboard-engine-stats</c>.
/// </summary>
public class DashboardEngineTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator PagedTable => Page.GetByTestId("dashboard-table-paged");
    private ILocator PagedRows => PagedTable.Locator("[data-slot=dashboard-table-row]");
    private ILocator Pages => PagedTable.GetByRole(AriaRole.Navigation, new() { Name = "Pages of Stores" });

    private ILocator RenderKey => Page.GetByTestId("dashboard-render-key");
    private ILocator KeyedCard => RenderKey.Locator("[data-slot=dashboard-card]").Filter(new() { HasText = "Orders, with a key" });
    private ILocator PlainCard => RenderKey.Locator("[data-slot=dashboard-card]").Filter(new() { HasText = "Orders, without a key" });

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task Paged_table_shows_25_of_60_rows_with_the_pages_of_the_table(string mode)
    {
        await Open(mode, "dashboard-engine-table");

        await Assertions.Expect(PagedRows).ToHaveCountAsync(25);
        await Assertions.Expect(PagedRows.First).ToContainTextAsync("Store 01");
        await Assertions.Expect(Pages).ToBeVisibleAsync();
        await Assertions.Expect(Pages.GetByRole(AriaRole.Button, new() { Name = "Page 3" }).Or(Pages.GetByRole(AriaRole.Link, new() { Name = "Page 3" }))).ToBeVisibleAsync();
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Last_page_shows_the_10_rows_left_and_a_new_sort_goes_back_to_page_1(string mode)
    {
        await Open(mode, "dashboard-engine-table");
        var state = Page.GetByTestId("dashboard-table-paged-state");

        await Pages.GetByRole(AriaRole.Button, new() { Name = "Page 3" }).ClickAsync();

        await Assertions.Expect(PagedRows).ToHaveCountAsync(10);
        await Assertions.Expect(PagedRows.First).ToContainTextAsync("Store 51");
        await Assertions.Expect(PagedRows.Last).ToContainTextAsync("Store 60");
        await Assertions.Expect(Pages.GetByRole(AriaRole.Button, new() { Name = "Page 3" })).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(state).ToContainTextAsync("Page 3");

        await PagedTable.Locator("[data-slot=dashboard-table-header]").Filter(new() { HasText = "Revenue" }).Locator("[data-slot=dashboard-table-sort]").ClickAsync();

        await Assertions.Expect(state).ToContainTextAsync("Page 1 · Sort: revenue");
        await Assertions.Expect(PagedRows).ToHaveCountAsync(25);
        await Assertions.Expect(Pages.GetByRole(AriaRole.Button, new() { Name = "Page 1" })).ToHaveAttributeAsync("aria-current", "page");
        // A numeric column sorts descending first: the revenue falls with the number of the store, so Store 01 leads.
        await Assertions.Expect(PagedRows.First).ToContainTextAsync("Store 01");
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Render_of_the_page_leaves_the_keyed_stat_untouched_until_its_key_changes(string mode)
    {
        await Open(mode, "dashboard-engine-stats");
        await Assertions.Expect(KeyedCard).ToContainTextAsync("Page render 1");
        // Every change of the DOM inside each card, from now on.
        await Page.EvaluateAsync("""
            () => {
              const cards = [...document.querySelectorAll('[data-testid=dashboard-render-key] [data-slot=dashboard-card]')];
              window.__mutations = cards.map(() => 0);
              cards.forEach((card, i) => new MutationObserver((records) => { window.__mutations[i] += records.length; })
                .observe(card, { subtree: true, childList: true, characterData: true, attributes: true }));
            }
            """);

        await RenderKey.GetByTestId("dashboard-render-key-render").ClickAsync();

        // The card without a key renders with the page; the keyed one is skipped and keeps its caption.
        await Assertions.Expect(PlainCard).ToContainTextAsync("Page render 2");
        await RenderKey.GetByTestId("dashboard-render-key-render").ClickAsync();
        await Assertions.Expect(PlainCard).ToContainTextAsync("Page render 3");
        var mutations = await Page.EvaluateAsync<int[]>("() => window.__mutations");
        Assert.Equal(0, mutations[0]);
        Assert.True(mutations[1] > 0, "the card without a key renders with the page");
        await Assertions.Expect(KeyedCard).ToContainTextAsync("Page render 1");

        // New data, a new key: the keyed card renders.
        await RenderKey.GetByTestId("dashboard-render-key-data").ClickAsync();

        await Assertions.Expect(KeyedCard).ToContainTextAsync("Page render 4");
        await Assertions.Expect(KeyedCard.Locator("[data-slot=dashboard-stat-value]")).ToHaveTextAsync("13.5K");
        Assert.True((await Page.EvaluateAsync<int[]>("() => window.__mutations"))[0] > 0);
    }

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task Compact_number_takes_the_suffix_of_French_with_a_no_break_space(string mode)
    {
        var page = await NewPage("fr-FR,fr;q=0.9", "fr-FR");
        await Open(page, mode, "dashboard-engine-stats");
        var value = page.GetByTestId("dashboard-render-key").Locator("[data-slot=dashboard-card]").First.Locator("[data-slot=dashboard-stat-value]");

        await Assertions.Expect(value).ToHaveTextAsync("12,5\u00a0k");
        Assert.Equal("12,5\u00a0k", (await value.TextContentAsync())!.Trim());
    }
}
