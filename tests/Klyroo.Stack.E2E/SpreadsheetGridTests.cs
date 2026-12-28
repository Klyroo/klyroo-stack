using System.Text.Json;

namespace Klyroo.Stack.E2E;

/// <summary>
/// The review table of KlySpreadsheetImport with <c>KeyboardNavigation="SpreadsheetKeyboardNavigation.Grid"</c> on <c>/components/spreadsheet-import</c>:
/// 40 rows (the 7th invalid), 25 per page. One Tab stop, the arrows, Home, End and Ctrl+End, the editor (typing, Enter, Escape, F2), PageDown across pages
/// with <c>aria-rowindex</c>, Space on the check box of a row, the filter of the rows with errors, and the keys of an input method composition (synthetic
/// events: Playwright cannot drive a real input method editor) and of a dead key. The keys are handled in the browser, but the grid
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

    [Theory]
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

    /// <summary>
    /// Dispatches a keydown to the focused element, as an input method editor sends it: <paramref name="composing"/> is <c>isComposing</c> (Chrome and Firefox
    /// while a conversion is open), and <paramref name="keyCode"/> 229 is what Safari sends for the Enter that confirms a conversion it already ended.
    /// </summary>
    private Task DispatchKey(string key, bool composing = false, int keyCode = 0) => Page.EvaluateAsync(
        """
        ([key, composing, keyCode]) => {
          const event = new KeyboardEvent('keydown', { key, isComposing: composing, bubbles: true, cancelable: true, composed: true });
          if (keyCode) Object.defineProperty(event, 'keyCode', { get: () => keyCode });
          document.activeElement.dispatchEvent(event);
        }
        """,
        new object[] { key, composing, keyCode });

    /// <summary>Checks that the focus keeps satisfying <paramref name="expected"/> for a while: long enough for a commit to come back from the server and render.</summary>
    private async Task Holds(Func<Focus, bool> expected, string what)
    {
        for (var deadline = DateTime.UtcNow.AddMilliseconds(1000); DateTime.UtcNow < deadline; await Task.Delay(100, TestContext.Current.CancellationToken))
        {
            var focus = await Active();
            Assert.True(expected(focus), $"{what}: the focus is on {focus}");
        }
    }

    private async Task FocusAgeOfFirstRow()
    {
        await FocusTheGrid();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("End");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 4) && f.Slot == "spreadsheet-cell-trigger", "the age of the first row");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Enter_and_Escape_of_a_composition_in_the_editor_neither_commit_nor_cancel_the_cell(string mode)
    {
        await OpenGrid(mode);
        await FocusAgeOfFirstRow();
        await Page.Keyboard.TypeAsync("42");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "42", "typing opens the editor");

        // The Enter that confirms a conversion, then the Escape that cancels one: the input method's, not the cell's.
        await DispatchKey("Enter", composing: true);
        await Holds(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "42", "a composing Enter leaves the editor open");
        await DispatchKey("Escape", composing: true);
        await Holds(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "42", "a composing Escape keeps the typed text");
        await Assertions.Expect(Page.GetByTestId("spreadsheet-grid-ages")).ToContainTextAsync("rows: 0, 1, 2");

        // The keys of the cell still work once the composition is over.
        await Page.Keyboard.TypeAsync("7");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectFocus(f => (f.Row, f.Col) == (2, 4) && f.Slot == "spreadsheet-cell-trigger", "Enter commits and moves down once");
        await Assertions.Expect(Page.GetByTestId("spreadsheet-grid-ages")).ToContainTextAsync("rows: 427, 1, 2");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Enter_with_keyCode_229_in_the_editor_does_not_commit_the_cell(string mode)
    {
        await OpenGrid(mode);
        await FocusAgeOfFirstRow();
        await Page.Keyboard.PressAsync("F2");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "0", "F2 edits with the value");
        await Page.Keyboard.TypeAsync("5");

        // Safari ends the composition before the keydown of the Enter that confirms it: isComposing is false, the keyCode 229 tells it apart.
        await DispatchKey("Enter", keyCode: 229);

        await Holds(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "05", "an Enter with keyCode 229 leaves the editor open");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 4) && f.Slot == "spreadsheet-cell-trigger", "Escape cancels and stays");
        await Assertions.Expect(Page.GetByTestId("spreadsheet-grid-ages")).ToContainTextAsync("rows: 0, 1, 2");
        await Assertions.Expect(Grid.Locator("tbody tr").First.Locator("[data-slot=spreadsheet-cell][data-field=age]")).Not.ToHaveAttributeAsync("data-edited", "true");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Keys_of_a_composition_on_a_cell_neither_move_nor_open_the_editor(string mode)
    {
        await OpenGrid(mode);
        await FocusAgeOfFirstRow();
        await Page.Keyboard.PressAsync("ArrowLeft");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 3) && f.Slot == "spreadsheet-cell-trigger", "the name of the first row");
        bool OnTheName(Focus f) => (f.Row, f.Col) == (1, 3) && f.Slot == "spreadsheet-cell-trigger";

        await DispatchKey("ArrowDown", composing: true);
        await Holds(OnTheName, "a composing ArrowDown does not move");
        await DispatchKey("Enter", keyCode: 229);
        await Holds(OnTheName, "an Enter with keyCode 229 does not open the editor");
        await DispatchKey("Process", keyCode: 229);
        await Holds(OnTheName, "a key the input method took does not type");
        await DispatchKey("a", composing: true);
        await Holds(OnTheName, "a composing letter does not type");

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocus(f => (f.Row, f.Col) == (2, 3), "the arrows still move once the composition is over");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Dead_key_types_nothing_and_the_accented_letter_it_makes_starts_editing(string mode)
    {
        await OpenGrid(mode);
        await FocusAgeOfFirstRow();
        await Page.Keyboard.PressAsync("ArrowLeft");
        await ExpectFocus(f => (f.Row, f.Col) == (1, 3) && f.Slot == "spreadsheet-cell-trigger", "the name of the first row");

        // ^ on a French keyboard: a dead key alone types nothing.
        await DispatchKey("Dead");
        await Holds(f => (f.Row, f.Col) == (1, 3) && f.Slot == "spreadsheet-cell-trigger", "a dead key does not open the editor");

        // The next key makes the accented letter, which starts editing with it (Playwright has no key for it on its layout: its keydown is synthetic).
        await DispatchKey("ê");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "ê", "the accented letter opens the editor with it");

        // In the editor, a dead key is a composition: the browser inserts the letter it makes without a keydown of its own.
        await DispatchKey("Dead", composing: true);
        await Page.Keyboard.InsertTextAsync("è");
        await ExpectFocus(f => f.Slot == "spreadsheet-cell-editor" && f.Text == "êè", "the letter of the dead key is inserted");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectFocus(f => (f.Row, f.Col) == (2, 3) && f.Slot == "spreadsheet-cell-trigger", "Enter commits and moves down");
        await Assertions.Expect(Grid.Locator("tbody tr").First.Locator("[data-slot=spreadsheet-cell][data-field=name]")).ToContainTextAsync("êè");
    }
}
