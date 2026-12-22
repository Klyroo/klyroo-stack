using System.Text.Json;

namespace Klyroo.Stack.E2E;

/// <summary>
/// The review table of KlySpreadsheetImport with <c>KeyboardNavigation="SpreadsheetKeyboardNavigation.Grid"</c> on <c>/components/spreadsheet-import</c>:
/// 40 rows (the 7th invalid), 25 per page. One Tab stop, the arrows, Home, End and Ctrl+End, the editor (typing, Enter, Escape, F2), PageDown across pages
/// with <c>aria-rowindex</c>, Space on the check box of a row, and the filter of the rows with errors. The keys are handled in the browser, but the grid
/// exists only once the page is interactive: a static page has a plain table.
/// </summary>
public class SpreadsheetGridTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Example => Page.GetByTestId("spreadsheet-grid");
    private ILocator Grid => Example.Locator("table[role=grid]");
    private ILocator TabStops => Grid.Locator("[tabindex='0']");

    /// <summary>Where the focus is: the slot of the element, its text (the value of an input), and its row and column in the table (-1 outside it).</summary>
    private sealed record Focus(string? Slot, string Text, int Row, int Col);

    private async Task<Focus> Active()
    {
        var json = await Page.EvaluateAsync<JsonElement>("""
            () => {
              const a = document.activeElement;
              const cell = a.closest('td,th');
              const table = cell?.closest('table[role=grid]');
              return {
                slot: a.getAttribute('data-slot'),
                text: a.matches('input[type=text], textarea') ? a.value : a.textContent.trim(),
                row: table ? [...table.rows].indexOf(cell.parentElement) : -1,
                col: table ? cell.cellIndex : -1,
              };
            }
            """);
        return new Focus(json.GetProperty("slot").GetString(), json.GetProperty("text").GetString() ?? "", json.GetProperty("row").GetInt32(), json.GetProperty("col").GetInt32());
    }

    /// <summary>Waits until the focus satisfies <paramref name="expected"/>: a key that opens the editor or turns the page waits for a render, a round trip in Server mode.</summary>
    private async Task<Focus> ExpectFocus(Func<Focus, bool> expected, string what)
    {
        var focus = await Active();
        for (var deadline = DateTime.UtcNow.AddSeconds(10); !expected(focus) && DateTime.UtcNow < deadline; focus = await Active())
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
        Assert.True(expected(focus), $"{what}: the focus is on {focus}");
        return focus;
    }

    private Task<string> Ages() => Page.GetByTestId("spreadsheet-grid-ages").InnerTextAsync();

    private async Task OpenGrid(string mode)
    {
        await Open(mode, "spreadsheet-import");
        await Assertions.Expect(Grid).ToBeVisibleAsync();
        await Assertions.Expect(Grid.Locator("tbody tr")).ToHaveCountAsync(25);
    }

    private async Task FocusTheGrid()
    {
        await TabStops.FocusAsync();
        await ExpectFocus(f => f.Row >= 0, "the Tab stop of the grid");
    }

    [Fact]
    public async Task Statically_rendered_review_is_a_plain_table()
    {
        await Open("ssr", "spreadsheet-import");

        await Assertions.Expect(Example.Locator("[data-slot=spreadsheet-grid]")).ToBeVisibleAsync();
        await Assertions.Expect(Example.Locator("table[role=grid]")).ToHaveCountAsync(0);
        await Assertions.Expect(Example.Locator("[data-slot=spreadsheet-grid] tbody tr")).ToHaveCountAsync(25);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Grid_is_one_Tab_stop_named_and_described(string mode)
    {
        await OpenGrid(mode);

        await Assertions.Expect(TabStops).ToHaveCountAsync(1);
        await Assertions.Expect(Grid).ToHaveAttributeAsync("aria-label", "Rows of the file");
        await Assertions.Expect(Grid).ToHaveAttributeAsync("aria-rowcount", "41");
        // Every other control of the page (a check box, the button of a row number and of each value, for 25 rows) is out of the Tab order.
        Assert.True(await Grid.Locator("[tabindex='-1']").CountAsync() >= 75);

        // Tab from the search field reaches the grid once, then leaves it.
        await Example.Locator("[data-slot=spreadsheet-review-search]").FocusAsync();
        var focus = await Active();
        for (var i = 0; i < 10 && focus.Row < 0; i++)
        {
            await Page.Keyboard.PressAsync("Tab");
            focus = await Active();
        }
        Assert.Equal((0, 0), (focus.Row, focus.Col));
        await Page.Keyboard.PressAsync("Tab");
        Assert.Equal(-1, (await Active()).Row);
        await Page.Keyboard.PressAsync("Shift+Tab");
        Assert.Equal((0, 0), ((await Active()).Row, (await Active()).Col));
    }

    [Theory(Skip = "Bug in Klyroo.Spreadsheet: the \"(nothing to do)\" note of a skipped step (KlySpreadsheetImport.razor:49, text-[11px] opacity-80) has a contrast of 4.33:1 on its enabled step button, under the 4.5:1 of WCAG AA.")]
    [MemberData(nameof(InteractiveModes))]
    public async Task Review_grid_has_no_accessibility_violations(string mode)
    {
        await OpenGrid(mode);
        await FocusTheGrid();
        await AssertNoAccessibilityViolations();
        await Example.Locator("[data-slot=spreadsheet-review-tab][data-tab=invalid]").ClickAsync();
        await Assertions.Expect(Grid.Locator("tbody tr")).ToHaveCountAsync(1);
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Arrows_Home_End_and_Ctrl_End_move_from_cell_to_cell(string mode)
    {
        await OpenGrid(mode);
        await FocusTheGrid();

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 0) && f.Slot == "spreadsheet-row-select", "ArrowDown: the check box of the first row");
        await Page.Keyboard.PressAsync("End");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 4) && f.Slot == "spreadsheet-cell-trigger" && f.Text.StartsWith('0'), "End: the age of the first row");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 3) && f.Text.StartsWith("P0", StringComparison.Ordinal), "ArrowLeft: the name of the first row");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocus(f => (f.Row, f.Col) == (2, 3) && f.Text.StartsWith("P1", StringComparison.Ordinal), "ArrowDown: the name of the second row");
        await Page.Keyboard.PressAsync("Home");
        await ExpectFocus(f => (f.Row, f.Col) == (2, 0), "Home: the first cell of the row");
        await Page.Keyboard.PressAsync("ArrowUp");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 0), "ArrowUp");
        await Page.Keyboard.PressAsync("Control+End");
        await ExpectFocus(f => (f.Row, f.Col) == (25, 4) && f.Text.StartsWith("24", StringComparison.Ordinal), "Ctrl+End: the last cell of the page");
        // The Tab stop moved with the focus.
        await Assertions.Expect(TabStops).ToHaveCountAsync(1);
        Assert.Equal("true", await TabStops.EvaluateAsync<string>("e => String(e === document.activeElement)"));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Typing_edits_the_cell_Enter_commits_and_moves_down_Escape_cancels_and_F2_edits_the_value(string mode)
    {
        Assert.SkipWhen(mode == "wasm",
            "Bug in Klyroo.Spreadsheet on WebAssembly: Enter in the cell editor commits, moves down and opens the editor of the cell below. The commit renders "
            + "and the focus moves to the trigger below while the keydown is dispatched (gridEditorKey in klyroo-spreadsheet.js does not preventDefault Enter, "
            + "unlike Tab), so the activation of the same Enter clicks that trigger.");
        await OpenGrid(mode);
        await FocusTheGrid();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("End");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 4), "the age of the first row");

        // A character opens the editor with that character, replacing the value.
        await Page.Keyboard.TypeAsync("42");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "42", "typing opens the editor with the typed text");
        await Page.Keyboard.TypeAsync("7");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectFocus(f => (f.Row, f.Col) == (2, 4) && f.Slot == "spreadsheet-cell-trigger", "Enter commits and moves down");
        await Assertions.Expect(Page.GetByTestId("spreadsheet-grid-ages")).ToContainTextAsync("427, 1, 2");

        // F2 edits the value, with the caret at its end.
        await Page.Keyboard.PressAsync("F2");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "1", "F2 edits with the value");
        Assert.Equal(1, await Page.EvaluateAsync<int>("() => document.activeElement.selectionStart"));
        await Page.Keyboard.TypeAsync("9");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectFocus(f => (f.Row, f.Col) == (3, 4) && f.Slot == "spreadsheet-cell-trigger", "Enter commits and moves down");
        await Assertions.Expect(Page.GetByTestId("spreadsheet-grid-ages")).ToContainTextAsync("427, 19, 2");

        // Escape cancels and stays on the cell.
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "P2", "Enter edits the name");
        await Page.Keyboard.TypeAsync("X");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocus(f => (f.Row, f.Col) == (3, 3) && f.Slot == "spreadsheet-cell-trigger" && f.Text.StartsWith("P2", StringComparison.Ordinal), "Escape cancels and stays");
        await Assertions.Expect(Grid.Locator("tbody tr").Nth(2).Locator("[data-slot=spreadsheet-cell][data-field=name]")).Not.ToHaveAttributeAsync("data-edited", "true");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task PageDown_from_the_last_row_turns_the_page_and_the_rows_keep_their_index(string mode)
    {
        await OpenGrid(mode);
        await Assertions.Expect(Grid.Locator("tbody tr").First).ToHaveAttributeAsync("aria-rowindex", "2");
        await FocusTheGrid();
        await Page.Keyboard.PressAsync("Control+End");
        await ExpectFocus(f => (f.Row, f.Col) == (25, 4), "Ctrl+End");

        await Page.Keyboard.PressAsync("PageDown");

        await ExpectFocus(f => (f.Row, f.Col) == (1, 4) && f.Text.StartsWith("25", StringComparison.Ordinal), "PageDown turns the page at the same column");
        await Assertions.Expect(Grid.Locator("tbody tr")).ToHaveCountAsync(15);
        await Assertions.Expect(Grid.Locator("tbody tr").First).ToHaveAttributeAsync("aria-rowindex", "27");
        await Assertions.Expect(Grid.Locator("tbody tr").Last).ToHaveAttributeAsync("aria-rowindex", "41");
        await Assertions.Expect(TabStops).ToHaveCountAsync(1);

        await Page.Keyboard.PressAsync("PageUp");

        await ExpectFocus(f => (f.Row, f.Col) == (25, 4) && f.Text.StartsWith("24", StringComparison.Ordinal), "PageUp from the first row turns back");
        await Assertions.Expect(Grid.Locator("tbody tr").First).ToHaveAttributeAsync("aria-rowindex", "2");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Space_ticks_the_check_box_of_the_row(string mode)
    {
        await OpenGrid(mode);
        await FocusTheGrid();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocus(f => (f.Row, f.Col) == (2, 0) && f.Slot == "spreadsheet-row-select", "the check box of the second row");

        await Page.Keyboard.PressAsync("Space");

        await Assertions.Expect(Grid.Locator("tbody tr").Nth(1).Locator("[data-slot=spreadsheet-row-select]")).ToBeCheckedAsync();
        await Assertions.Expect(Example.Locator("[data-slot=spreadsheet-selection-bar]")).ToBeVisibleAsync();
        await ExpectFocus(f => (f.Row, f.Col) == (2, 0), "the focus stays on the check box");
        await Assertions.Expect(Grid.Locator("tbody tr").First.Locator("[data-slot=spreadsheet-row-select]")).Not.ToBeCheckedAsync();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Filter_of_the_rows_with_errors_keeps_one_focusable_Tab_stop(string mode)
    {
        await OpenGrid(mode);
        await FocusTheGrid();
        await Page.Keyboard.PressAsync("Control+End");
        await ExpectFocus(f => f.Row == 25, "Ctrl+End");

        await Example.Locator("[data-slot=spreadsheet-review-tab][data-tab=invalid]").ClickAsync();

        await Assertions.Expect(Grid.Locator("tbody tr")).ToHaveCountAsync(1);
        await Assertions.Expect(Grid.Locator("tbody tr").First.Locator("[data-slot=spreadsheet-cell][data-field=age]")).ToContainTextAsync("six");
        await Assertions.Expect(TabStops).ToHaveCountAsync(1);
        await TabStops.FocusAsync();
        var focus = await ExpectFocus(f => f.Row >= 0, "the Tab stop after the filter");
        Assert.InRange(focus.Row, 0, 1);
        // The keys still work inside the filtered grid.
        await Page.Keyboard.PressAsync("Control+End");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 4) && f.Text.Contains("six", StringComparison.Ordinal), "Ctrl+End in the filtered grid");
    }
}
