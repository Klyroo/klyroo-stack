namespace Klyroo.Stack.E2E;

/// <summary>
/// Inline editing of a data list table (<c>EditMode</c>) on <c>/components/data-list-editing</c>: a cell opened with Enter, F2 or a double click, committed with Enter
/// (down) or Tab (to the next editable cell), canceled with Escape; a value refused by the column or by the app keeps the editor with a message tied to the field;
/// a whole row edited with Save and Cancel. A static page draws a plain table.
/// </summary>
public class DataListEditingTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private const string Slug = "data-list-editing";

    private ILocator Cells => Page.GetByTestId("list-edit-cells");
    private ILocator Rows => Page.GetByTestId("list-edit-row");
    private ILocator CellsSaved => Page.GetByTestId("list-edit-cells-saved");
    private ILocator RowsSaved => Page.GetByTestId("list-edit-row-saved");

    private static ILocator Cell(ILocator list, int row, int column) => list.Locator("tbody tr").Nth(row).Locator("td").Nth(column);

    private static ILocator Field(ILocator cell) => cell.Locator("[data-slot=cell-editor] [data-kly-edit-field]");

    // The grid's Tab stop (the first header cell until a cell is focused), then the arrows to a body cell.
    private async Task FocusCell(ILocator list, int row, int column)
    {
        await list.Locator("table [tabindex='0']").FocusAsync();
        for (var r = 0; r <= row; r++) await Page.Keyboard.PressAsync("ArrowDown");
        for (var c = 0; c < column; c++) await Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(Cell(list, row, column)).ToBeFocusedAsync();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Enter_opens_a_cell_and_commits_it_moving_down_and_Escape_puts_the_value_back(string mode)
    {
        await Open(mode, Slug);
        await Assertions.Expect(Cells.Locator("table")).ToHaveAttributeAsync("role", "grid");
        await Assertions.Expect(Cells.Locator("table")).ToHaveAttributeAsync("data-kly-edit", "cell");
        var name = Cell(Cells, 0, 1);
        await FocusCell(Cells, 0, 1);

        await Page.Keyboard.PressAsync("Enter");
        var field = Field(name);
        await Assertions.Expect(field).ToBeFocusedAsync();
        await Assertions.Expect(field).ToHaveValueAsync("Ethiopia Yirgacheffe");
        await Assertions.Expect(field).ToHaveAttributeAsync("aria-label", "Name");
        await field.FillAsync("Ethiopia Kochere");
        await Page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(CellsSaved).ToHaveTextAsync("Saved ETH-250: name Ethiopia Yirgacheffe → Ethiopia Kochere");
        await Assertions.Expect(name).ToHaveTextAsync("Ethiopia Kochere");
        await Assertions.Expect(Cells.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
        // Enter moves down a row, as in a spreadsheet.
        var below = Cell(Cells, 1, 1);
        await Assertions.Expect(below).ToBeFocusedAsync();

        // F2 opens it too; Escape closes it without saving and keeps the focus on the cell.
        await Page.Keyboard.PressAsync("F2");
        await Assertions.Expect(Field(below)).ToBeFocusedAsync();
        await Field(below).FillAsync("Colombia Supremo");
        await Page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(Cells.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
        await Assertions.Expect(below).ToHaveTextAsync("Colombia Huila");
        await Assertions.Expect(below).ToBeFocusedAsync();
        await Assertions.Expect(CellsSaved).ToHaveTextAsync("Saved ETH-250: name Ethiopia Yirgacheffe → Ethiopia Kochere");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_refused_value_keeps_the_editor_with_its_message_and_Tab_moves_to_the_next_editable_cell(string mode)
    {
        await Open(mode, Slug);
        var name = Cell(Cells, 1, 1);
        await FocusCell(Cells, 1, 1);

        // The column refuses an empty name: the message is an alert tied to the field, and the focus stays in the field.
        await Page.Keyboard.PressAsync("F2");
        await Field(name).FillAsync("");
        await Page.Keyboard.PressAsync("Enter");
        var error = name.Locator("[data-slot=cell-edit-error]");
        await Assertions.Expect(error).ToHaveTextAsync("A product needs a name");
        await Assertions.Expect(error).ToHaveAttributeAsync("role", "alert");
        await Assertions.Expect(Field(name)).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Field(name)).ToHaveAttributeAsync("aria-describedby", (await error.GetAttributeAsync("id"))!);
        await Assertions.Expect(Field(name)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(name).ToHaveTextAsync("Colombia Huila");
        await Assertions.Expect(name).ToBeFocusedAsync();

        // The stock: text that is not a number is refused, and so is a value the app refuses in OnCellCommit.
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowRight");
        var stock = Cell(Cells, 1, 3);
        await Assertions.Expect(stock).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Field(stock)).ToHaveValueAsync("86");
        await Field(stock).FillAsync("lots");
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(stock.Locator("[data-slot=cell-edit-error]")).ToHaveTextAsync("Enter a valid value");
        await Assertions.Expect(Field(stock)).ToBeFocusedAsync();

        await Field(stock).FillAsync("900");
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(stock.Locator("[data-slot=cell-edit-error]")).ToHaveTextAsync("The warehouse holds at most 500 bags");
        await Assertions.Expect(Field(stock)).ToBeFocusedAsync();
        await Assertions.Expect(CellsSaved).ToHaveTextAsync("No change saved yet.");

        // Accepted: Tab saves it and opens the next editable cell of the row, the status, with the focus in its select.
        await Field(stock).FillAsync("120");
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(CellsSaved).ToHaveTextAsync("Saved COL-250: stock 86 → 120");
        await Assertions.Expect(stock).ToHaveTextAsync("120");
        var status = Cell(Cells, 1, 4);
        await Assertions.Expect(status.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(1);
        await Assertions.Expect(status.Locator("[data-slot=cell-editor] :focus")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(status).ToBeFocusedAsync();
        await Assertions.Expect(Cells.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Read_only_cells_do_not_open_and_a_double_click_opens_an_editable_one(string mode)
    {
        await Open(mode, Slug);

        // The SKU is not editable, nor the status of a discontinued product.
        var sku = Cell(Cells, 0, 0);
        await Assertions.Expect(sku).ToHaveAttributeAsync("aria-readonly", "true");
        await Assertions.Expect(Cell(Cells, 5, 4)).ToHaveAttributeAsync("aria-readonly", "true");
        await Assertions.Expect(Cell(Cells, 0, 4)).ToHaveAttributeAsync("data-kly-editable", "true");
        await FocusCell(Cells, 0, 0);
        await Page.Keyboard.PressAsync("Enter");
        await Page.Keyboard.PressAsync("F2");
        await Assertions.Expect(sku).ToBeFocusedAsync();
        await Assertions.Expect(Cells.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);

        var price = Cell(Cells, 2, 2);
        await price.DblClickAsync();
        await Assertions.Expect(Field(price)).ToBeFocusedAsync();
        await Assertions.Expect(Field(price)).ToHaveAttributeAsync("aria-label", "Price");
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(price).ToBeFocusedAsync();
        await Assertions.Expect(Cells.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_row_is_edited_as_a_whole_and_Save_or_Cancel_gives_the_focus_back_to_the_row(string mode)
    {
        await Open(mode, Slug);
        await Assertions.Expect(Rows.Locator("table")).ToHaveAttributeAsync("data-kly-edit", "row");
        var row = Rows.Locator("tbody tr").Nth(1);
        var hours = Cell(Rows, 1, 2);

        // A double click opens every editable cell of the row; the date it started stays read-only.
        await hours.DblClickAsync();
        await Assertions.Expect(row.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(4);
        await Assertions.Expect(Cell(Rows, 1, 4).Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
        await Assertions.Expect(Field(hours)).ToBeFocusedAsync();
        await Assertions.Expect(Field(hours)).ToHaveValueAsync("32");

        // Out of range: Save is refused, the message is tied to the field.
        await Field(hours).FillAsync("60");
        await row.Locator("[data-slot=row-edit-save]").ClickAsync();
        var error = hours.Locator("[data-slot=cell-edit-error]");
        await Assertions.Expect(error).ToHaveTextAsync("Between 1 and 48 hours");
        await Assertions.Expect(Field(hours)).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Field(hours)).ToHaveAttributeAsync("aria-describedby", (await error.GetAttributeAsync("id"))!);
        await Assertions.Expect(RowsSaved).ToHaveTextAsync("No row saved yet.");

        // Fixed, and saved from the keyboard: the focus goes back to the cell of the button, not to the page.
        await Field(hours).FillAsync("36");
        var save = row.Locator("[data-slot=row-edit-save]");
        await save.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(RowsSaved).ToHaveTextAsync("Saved the row of Lucas Martin, changed: hours");
        await Assertions.Expect(row.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
        await Assertions.Expect(hours).ToHaveTextAsync("36");
        await Assertions.Expect(Cell(Rows, 1, 3)).ToBeFocusedAsync();

        // Enter opens the row from the keyboard too (the arrows go on from the cell that has the focus); Cancel puts every value back.
        await Page.Keyboard.PressAsync("ArrowUp");
        await Page.Keyboard.PressAsync("Home");
        await Assertions.Expect(Cell(Rows, 0, 0)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        var first = Rows.Locator("tbody tr").Nth(0);
        await Assertions.Expect(first.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(4);
        await Assertions.Expect(Field(Cell(Rows, 0, 0))).ToBeFocusedAsync();
        await Field(Cell(Rows, 0, 0)).FillAsync("Amara Okafor-Lee");
        await first.Locator("[data-slot=row-edit-cancel]").FocusAsync();
        await Page.Keyboard.PressAsync("Space");
        await Assertions.Expect(first.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
        await Assertions.Expect(Cell(Rows, 0, 0)).ToHaveTextAsync("Amara Okafor");
        await Assertions.Expect(Cell(Rows, 0, 3)).ToBeFocusedAsync();
        await Assertions.Expect(RowsSaved).ToHaveTextAsync("Saved the row of Lucas Martin, changed: hours");
    }

    [Fact]
    public async Task Statically_rendered_tables_are_plain_and_read_only()
    {
        await Open("ssr", Slug);

        foreach (var list in new[] { Cells, Rows })
        {
            var table = list.Locator("table");
            await Assertions.Expect(table.Locator("tbody tr")).Not.ToHaveCountAsync(0);
            await Assertions.Expect(table).Not.ToHaveAttributeAsync("role", "grid");
            await Assertions.Expect(table).Not.ToHaveAttributeAsync("data-kly-edit", new System.Text.RegularExpressions.Regex("."));
            await Assertions.Expect(table.Locator("td[data-kly-editable]")).ToHaveCountAsync(0);
        }
        await Assertions.Expect(Cell(Cells, 0, 1)).ToHaveTextAsync("Ethiopia Yirgacheffe");
        await Cell(Cells, 0, 1).DblClickAsync();
        await Assertions.Expect(Cells.Locator("[data-slot=cell-editor]")).ToHaveCountAsync(0);
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Editors_and_their_messages_have_no_accessibility_violations(string mode)
    {
        await Open(mode, Slug);

        // A refused cell, with its message, and a row open for editing.
        var name = Cell(Cells, 0, 1);
        await name.DblClickAsync();
        await Field(name).FillAsync("");
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(name.Locator("[data-slot=cell-edit-error]")).ToBeVisibleAsync();
        await Cell(Rows, 2, 0).DblClickAsync();
        await Assertions.Expect(Rows.Locator("tbody tr").Nth(2).Locator("[data-slot=cell-editor]")).ToHaveCountAsync(4);

        await AssertNoAccessibilityViolations();
    }
}
