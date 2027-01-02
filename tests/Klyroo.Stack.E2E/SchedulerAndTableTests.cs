namespace Klyroo.Stack.E2E;

/// <summary>The scheduler, the date range picker, the copy button, the sorted table with rows that open and the editor in Markdown.</summary>
public class SchedulerAndTableTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator In(string testId, string selector) => Page.Locator($"[data-testid={testId}] {selector}");

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Scheduler_adds_an_event_with_the_keyboard_and_moves_between_periods(string mode)
    {
        await Open(mode, "scheduler");
        var scheduler = Page.GetByTestId("scheduler");
        await scheduler.GetByRole(AriaRole.Button, new() { Name = "Week", Exact = true }).ClickAsync();
        // One stop in the Tab order for all the empty times.
        var stop = In("scheduler", "button[data-row][tabindex='0']");
        await Assertions.Expect(stop).ToHaveCountAsync(1);

        await stop.FocusAsync();
        foreach (var key in new[] { "ArrowDown", "ArrowDown", "ArrowRight", "ArrowUp" }) await Page.Keyboard.PressAsync(key);
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Page.GetByTestId("scheduler-state")).ToHaveTextAsync("Added on 2026-11-20 at 08:30");

        await scheduler.GetByRole(AriaRole.Button, new() { Name = "Next period" }).ClickAsync();
        await Assertions.Expect(In("scheduler", "[data-slot=title]")).ToHaveTextAsync("November 22 – November 28, 2026");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Scheduler_asks_for_the_events_of_the_days_it_shows(string mode)
    {
        await Open(mode, "scheduler");
        await Assertions.Expect(Page.GetByTestId("shift-count")).ToHaveTextAsync("12 shifts");

        await Page.GetByTestId("scheduler-load").GetByRole(AriaRole.Button, new() { Name = "Day", Exact = true }).ClickAsync();

        await Assertions.Expect(Page.GetByTestId("shift-count")).ToHaveTextAsync("2 shifts");
    }

    [Theory]
    [InlineData("Month")]
    [InlineData("Week")]
    [InlineData("Day")]
    [InlineData("Agenda")]
    public async Task Every_view_of_the_scheduler_has_no_accessibility_violations(string view)
    {
        await Open("server", "scheduler");
        await Page.GetByTestId("scheduler").GetByRole(AriaRole.Button, new() { Name = view, Exact = true }).ClickAsync();
        await Assertions.Expect(Page.GetByTestId("scheduler").GetByRole(AriaRole.Button, new() { Name = view, Exact = true })).ToHaveAttributeAsync("aria-pressed", "true");

        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Date_range_picker_sends_a_range_once_both_days_are_chosen(string mode)
    {
        await Open(mode, "date-range-picker");
        var state = Page.GetByTestId("period-state");
        var open = Page.GetByTestId("period").GetByRole(AriaRole.Button, new() { Name = "Choose dates" });
        await open.ClickAsync();
        await Assertions.Expect(In("period", "button[data-date='2026-11-02']")).ToBeFocusedAsync();

        await In("period", "button[data-date='2026-11-17']").ClickAsync();
        await Assertions.Expect(state).ToHaveTextAsync("Selected: 2026-11-02 to 2026-11-13");
        // The other way round: the two days are put in order.
        await In("period", "button[data-date='2026-11-09']").ClickAsync();
        await Assertions.Expect(state).ToHaveTextAsync("Selected: 2026-11-09 to 2026-11-17");

        await open.ClickAsync();
        await AssertNoAccessibilityViolations();
        await Page.GetByTestId("period").GetByRole(AriaRole.Button, new() { Name = "Last 7 days" }).ClickAsync();
        await Assertions.Expect(state).ToHaveTextAsync("Selected: 2026-11-13 to 2026-11-19");
    }

    [Fact]
    public async Task Date_range_picker_posts_from_a_static_page()
    {
        await Open("ssr", "date-range-picker");
        var submit = Page.GetByRole(AriaRole.Button, new() { Name = "Book", Exact = true });
        await submit.ClickAsync();
        await Assertions.Expect(Page.GetByText("Choose both dates.").First).ToBeVisibleAsync();

        await In("stay", "input[name$='.Start']").FillAsync("2026-11-20");
        await In("stay", "input[name$='.End']").FillAsync("2026-11-23");
        await submit.ClickAsync();

        await Assertions.Expect(Page.GetByTestId("stay-saved")).ToHaveTextAsync("Booked: 2026-11-20 to 2026-11-23");
    }

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task Copy_button_copies_and_says_so(string mode)
    {
        // Firefox and WebKit have no permission to read the clipboard back: there the message is what is checked.
        var canRead = BrowserName == "chromium";
        if (canRead) await Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await Open(mode, "copy-button");
        var button = Page.GetByTestId("copy-command");
        await button.ClickAsync();

        await Assertions.Expect(Page.Locator("kly-copy").Filter(new() { Has = button }).GetByRole(AriaRole.Status)).ToHaveTextAsync("Copied");
        if (canRead) Assert.Equal("dotnet add package Klyroo.UI", await Page.EvaluateAsync<string>("navigator.clipboard.readText()"));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Table_opens_a_row_and_reports_its_sort_but_a_button_in_the_row_keeps_its_click(string mode)
    {
        await Open(mode, "table");
        var state = Page.GetByTestId("invoices-state");
        await Assertions.Expect(In("invoices", "tbody tr td").First).ToHaveTextAsync("INV-201");

        await In("invoices", "tbody tr:nth-child(1) kly-copy button").ClickAsync();
        await Assertions.Expect(state).ToHaveTextAsync("Opened: none. Order: Due.");
        await In("invoices", "tbody tr:nth-child(2) td:nth-child(2)").ClickAsync();
        await Assertions.Expect(state).ToHaveTextAsync("Opened: INV-203. Order: Due.");

        await In("invoices", "thead").GetByRole(AriaRole.Button, new() { Name = "Amount" }).ClickAsync();
        await Assertions.Expect(state).ToHaveTextAsync("Opened: INV-203. Order: Amount.");
        await Assertions.Expect(In("invoices", "tbody tr td").First).ToHaveTextAsync("INV-203");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Editor_writes_markdown(string mode)
    {
        await Open(mode, "editor");
        var editor = In("markdown-editor", ".ProseMirror");
        await editor.ScrollIntoViewIfNeededAsync();
        await editor.ClickAsync();
        await Page.Keyboard.PressAsync("ControlOrMeta+End");
        await Page.Keyboard.PressAsync("Enter");
        await Page.Keyboard.TypeAsync("Written in the **browser** ");

        await Assertions.Expect(Page.GetByTestId("markdown-source")).ToContainTextAsync("Written in the **browser**");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_list_follows_its_source(string mode)
    {
        await Open(mode, "data-list");
        var rows = In("list-source", "tbody tr");
        await Assertions.Expect(rows).ToHaveCountAsync(4);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Add an invoice" }).ClickAsync();

        await Assertions.Expect(rows).ToHaveCountAsync(5);
    }
}
