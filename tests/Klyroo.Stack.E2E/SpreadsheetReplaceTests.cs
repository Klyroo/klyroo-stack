namespace Klyroo.Stack.E2E;

/// <summary>
/// The find and replace of KlySpreadsheetImport (<c>FindAndReplace="true"</c>) on <c>/components/spreadsheet-import</c>: six contacts in the review, two of
/// them with a country spelled out ("France", "france") where the column wants a two-letter code, and a Code column the user may not edit. The toggle
/// with <c>aria-expanded</c>, the columns offered, the live count, Replace all (button and Enter) with the cells, the review counts and the live region,
/// Undo of a replaced cell in the row inspector, Escape back to the toggle, and axe on the open panel. The panel works once the page is interactive.
/// </summary>
public class SpreadsheetReplaceTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Example => Page.GetByTestId("spreadsheet-replace-example");
    private ILocator Toggle => Example.Locator("[data-slot=spreadsheet-replace-toggle]");
    private ILocator Panel => Example.Locator("[data-slot=spreadsheet-replace]");
    private ILocator Column => Panel.Locator("[data-slot=spreadsheet-replace-column]");
    private ILocator Find => Panel.Locator("[data-slot=spreadsheet-replace-find]");
    private ILocator With => Panel.Locator("[data-slot=spreadsheet-replace-with]");
    private ILocator Whole => Panel.Locator("[data-slot=spreadsheet-replace-whole]");
    private ILocator Apply => Panel.Locator("[data-slot=spreadsheet-replace-apply]");
    private ILocator Count => Panel.Locator("[data-slot=spreadsheet-replace-count]");
    private ILocator Live => Example.Locator("[data-slot=spreadsheet-live]");
    private ILocator Countries => Page.GetByTestId("spreadsheet-replace-countries");

    private ILocator CountryOfRow(int index) => Example.Locator($"[data-slot=spreadsheet-row][data-index='{index}'] [data-slot=spreadsheet-cell][data-field=country]");

    private async Task OpenReview(string mode)
    {
        await Open(mode, "spreadsheet-import");
        await Assertions.Expect(Example.Locator("[data-slot=spreadsheet-row]")).ToHaveCountAsync(6);
        await Assertions.Expect(Countries).ToHaveTextAsync("Countries: FR, France, FI, france, GB, NL");
    }

    private async Task OpenPanel()
    {
        await Toggle.ClickAsync();
        await Assertions.Expect(Panel).ToBeVisibleAsync();
        // The panel moves the focus to Find once it has rendered.
        await Assertions.Expect(Find).ToBeFocusedAsync();
    }

    /// <summary>Types a text into a box of the panel in one task of the page, so a busy machine cannot hold the keys apart.</summary>
    private static async Task Type(ILocator box, string text)
    {
        await box.FillAsync("");
        await TypeInOneTask(box, text);
    }

    [Fact]
    public async Task Statically_rendered_review_shows_the_closed_toggle()
    {
        await Open("ssr", "spreadsheet-import");

        await Assertions.Expect(Toggle).ToHaveTextAsync("Find and replace");
        await Assertions.Expect(Toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(Panel).ToHaveCountAsync(0);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Toggle_shows_the_panel_with_aria_expanded_and_offers_the_editable_columns(string mode)
    {
        await OpenReview(mode);
        await Assertions.Expect(Toggle).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Null(await Toggle.GetAttributeAsync("aria-controls"));

        await OpenPanel();

        await Assertions.Expect(Toggle).ToHaveAttributeAsync("aria-expanded", "true");
        var controls = await Toggle.GetAttributeAsync("aria-controls");
        Assert.False(string.IsNullOrEmpty(controls));
        Assert.Equal(controls, await Panel.GetAttributeAsync("id"));
        await Assertions.Expect(Panel).ToHaveAttributeAsync("role", "group");
        await Assertions.Expect(Panel).ToHaveAccessibleNameAsync("Replace a value in a column");
        await Assertions.Expect(Find).ToHaveAccessibleNameAsync("Find");
        await Assertions.Expect(With).ToHaveAccessibleNameAsync("Replace with");
        await Assertions.Expect(Whole).ToBeCheckedAsync();
        // Code is not editable: it is not offered.
        Assert.Equal(["Name", "Country"], (await Column.Locator("option").AllInnerTextsAsync()).Select(t => t.Trim()));

        // The toggle closes it again.
        await Toggle.ClickAsync();
        await Assertions.Expect(Panel).ToHaveCountAsync(0);
        await Assertions.Expect(Toggle).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Panel_counts_the_cells_to_change_as_the_user_types_and_chooses_the_column(string mode)
    {
        await OpenReview(mode);
        await OpenPanel();
        await Assertions.Expect(Count).ToHaveTextAsync("No cell to change");
        await Assertions.Expect(Apply).ToBeDisabledAsync();

        await Column.SelectOptionAsync("country");
        await Type(Find, "france");
        await Type(With, "FR");

        // The whole cell, letter case ignored: "France" and "france".
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells to change");
        await Assertions.Expect(Apply).ToBeEnabledAsync();
        await Assertions.Expect(Apply).ToHaveAccessibleDescriptionAsync("2 cells to change");

        // Another column has no such cell.
        await Column.SelectOptionAsync("name");
        await Assertions.Expect(Count).ToHaveTextAsync("No cell to change");
        await Assertions.Expect(Apply).ToBeDisabledAsync();

        // A part of a cell: "fr" is in "FR", "France" and "france", and a replacement that changes the letter case is a change.
        await Column.SelectOptionAsync("country");
        await Whole.UncheckAsync();
        await Type(Find, "fr");
        await Type(With, "Fr");
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells to change");
        await Whole.CheckAsync();
        await Assertions.Expect(Count).ToHaveTextAsync("1 cell to change");
        // Counting changed nothing.
        await Assertions.Expect(Countries).ToHaveTextAsync("Countries: FR, France, FI, france, GB, NL");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Replace_all_changes_the_cells_fixes_the_rows_and_announces_the_count(string mode)
    {
        await OpenReview(mode);
        await Assertions.Expect(Example.Locator("[data-slot=spreadsheet-review-tab][data-tab=invalid]")).ToContainTextAsync("2");
        await OpenPanel();
        await Column.SelectOptionAsync("country");
        await Type(Find, "france");
        await Type(With, "FR");
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells to change");

        await Apply.ClickAsync();

        await Assertions.Expect(Countries).ToHaveTextAsync("Countries: FR, FR, FI, FR, GB, NL");
        await Assertions.Expect(CountryOfRow(1)).ToHaveAttributeAsync("data-edited", "true");
        await Assertions.Expect(CountryOfRow(3)).ToHaveAttributeAsync("data-edited", "true");
        await Assertions.Expect(CountryOfRow(0)).Not.ToHaveAttributeAsync("data-edited", "true");
        // The live region says how many cells changed before the counts of the review, which no longer has a row with errors.
        await Assertions.Expect(Live).ToHaveTextAsync("2 cells replaced. To import: 6. With errors: 0. Left out: 0.");
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells replaced");
        await Assertions.Expect(Apply).ToBeDisabledAsync();
        // The disabled button lost the focus: the next search starts in Find.
        await Assertions.Expect(Find).ToBeFocusedAsync();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Enter_in_a_text_box_replaces(string mode)
    {
        await OpenReview(mode);
        await OpenPanel();
        await Column.SelectOptionAsync("country");
        await Type(Find, "fi");
        await Type(With, "SE");
        await Assertions.Expect(Count).ToHaveTextAsync("1 cell to change");

        await With.PressAsync("Enter");

        await Assertions.Expect(Countries).ToHaveTextAsync("Countries: FR, France, SE, france, GB, NL");
        await Assertions.Expect(Live).ToContainTextAsync("1 cell replaced.");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Undo_in_the_row_inspector_reverts_a_replaced_cell(string mode)
    {
        await OpenReview(mode);
        await OpenPanel();
        await Column.SelectOptionAsync("country");
        await Type(Find, "france");
        await Type(With, "FR");
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells to change");
        await Apply.ClickAsync();
        await Assertions.Expect(Countries).ToHaveTextAsync("Countries: FR, FR, FI, FR, GB, NL");

        await Example.Locator("[data-slot=spreadsheet-row][data-index='1'] [data-slot=spreadsheet-inspect-button]").ClickAsync();
        var inspector = Example.Locator("[data-slot=spreadsheet-row-inspector]");
        await Assertions.Expect(inspector.Locator("[data-slot=inspector-edits]")).ToContainTextAsync("Country: France → FR");

        await inspector.Locator("[data-slot=inspector-revert]").ClickAsync();

        // Only that cell goes back to the text of the file, and its row is blocked again.
        await Assertions.Expect(Countries).ToHaveTextAsync("Countries: FR, France, FI, FR, GB, NL");
        await Assertions.Expect(CountryOfRow(1)).Not.ToHaveAttributeAsync("data-edited", "true");
        await Assertions.Expect(CountryOfRow(3)).ToHaveAttributeAsync("data-edited", "true");
        await Assertions.Expect(inspector.Locator("[data-slot=inspector-edits]")).ToHaveCountAsync(0);
        await Assertions.Expect(Live).ToHaveTextAsync("To import: 5. With errors: 1. Left out: 0.");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Escape_closes_the_panel_and_gives_the_focus_back_to_the_toggle(string mode)
    {
        await OpenReview(mode);
        await OpenPanel();
        await Type(Find, "fr");

        await Find.PressAsync("Escape");

        await Assertions.Expect(Panel).ToHaveCountAsync(0);
        await Assertions.Expect(Toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(Toggle).ToBeFocusedAsync();

        // Close does the same from the button.
        await OpenPanel();
        await Panel.Locator("[data-slot=spreadsheet-replace-close]").ClickAsync();
        await Assertions.Expect(Panel).ToHaveCountAsync(0);
        await Assertions.Expect(Toggle).ToBeFocusedAsync();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Open_panel_has_no_accessibility_violations(string mode)
    {
        await OpenReview(mode);
        await OpenPanel();
        await Column.SelectOptionAsync("country");
        await Type(Find, "france");
        await Type(With, "FR");
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells to change");

        await AssertNoAccessibilityViolations();

        await Apply.ClickAsync();
        await Assertions.Expect(Count).ToHaveTextAsync("2 cells replaced");
        await AssertNoAccessibilityViolations();
    }
}
