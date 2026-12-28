using System.Text.RegularExpressions;

namespace Klyroo.Stack.E2E;

/// <summary>
/// The editable dashboard grid (<c>KlyDashboardGrid</c> with <c>Layout</c>, <c>LayoutChanged</c> and <c>Editable</c>) on <c>/components/dashboard-engine-layout</c>:
/// a block is picked up by its handle and moved and resized with the arrow keys, the step buttons or a pointer, every step is announced, the blocks keep the
/// reading order of the layout in the DOM (and so in the Tab order), a static block has no handle, and every drop raises <c>LayoutChanged</c> once.
/// </summary>
public class DashboardLayoutTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private const string Slug = "dashboard-engine-layout";

    private ILocator Example => Page.GetByTestId("dashboard-layout");
    private ILocator Items => Example.Locator("[data-slot=dashboard-grid-item]");
    private ILocator Live => Example.Locator("[data-slot=dashboard-grid-live]");
    private ILocator Saves => Example.GetByTestId("dashboard-layout-saves");
    private ILocator Block(string id) => Example.Locator($"[data-slot=dashboard-grid-item][data-grid-item='{id}']");
    private ILocator Handle(string name) => Example.GetByRole(AriaRole.Button, new() { Name = "Move " + name, Exact = true });

    private Task<string[]> Order() => Items.EvaluateAllAsync<string[]>("items => items.map(i => i.getAttribute('data-grid-item'))");

    private async Task ExpectPlace(string id, int x, int y, int w, int h)
    {
        var block = Block(id);
        await Assertions.Expect(block).ToHaveAttributeAsync("data-x", x.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assertions.Expect(block).ToHaveAttributeAsync("data-y", y.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assertions.Expect(block).ToHaveAttributeAsync("data-w", w.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assertions.Expect(block).ToHaveAttributeAsync("data-h", h.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private async Task Arrange()
    {
        await Example.GetByTestId("dashboard-layout-edit").CheckAsync();
        // The status block is static: the five others get a handle.
        await Assertions.Expect(Example.Locator("[data-slot=dashboard-grid-handle]")).ToHaveCountAsync(5);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_keyboard_picks_a_block_up_moves_and_resizes_it_and_every_step_is_announced(string mode)
    {
        await Open(mode, Slug);
        await Assertions.Expect(Example.Locator("[data-slot=dashboard-grid-handle]")).ToHaveCountAsync(0);
        await Arrange();
        await ExpectPlace("revenue", 0, 2, 4, 2);
        var handle = Handle("Revenue");
        await Assertions.Expect(handle).ToHaveAttributeAsync("aria-pressed", "false");

        await handle.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Live).ToHaveTextAsync("Revenue picked up.");
        await Assertions.Expect(handle).ToHaveAttributeAsync("aria-pressed", "true");
        await Assertions.Expect(Block("revenue").Locator("[data-slot=dashboard-grid-tool]")).ToHaveCountAsync(8);

        await Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(Live).ToHaveTextAsync("Revenue moved to column 2, row 3.");
        await ExpectPlace("revenue", 1, 2, 4, 2);
        await Page.Keyboard.PressAsync("Shift+ArrowDown");
        await Assertions.Expect(Live).ToHaveTextAsync("Revenue resized to 4 columns by 3 rows.");
        await ExpectPlace("revenue", 1, 2, 4, 3);
        // A move is not a change yet: the app hears of it at the drop.
        await Assertions.Expect(Saves).ToHaveTextAsync("Layouts saved: 0");

        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Live).ToHaveTextAsync("Revenue dropped at column 2, row 3.");
        await Assertions.Expect(handle).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(handle).ToBeFocusedAsync();
        await Assertions.Expect(Saves).ToHaveTextAsync("Layouts saved: 1");
        await Assertions.Expect(Example.GetByTestId("dashboard-layout-json")).ToContainTextAsync("{\"id\":\"revenue\",\"x\":1,\"y\":2,\"w\":4,\"h\":3,");

        // Escape puts a block back where it was picked up, and nothing is saved.
        var orders = Handle("Orders");
        await orders.FocusAsync();
        await Page.Keyboard.PressAsync("Space");
        await Assertions.Expect(Live).ToHaveTextAsync("Orders picked up.");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(Live).ToHaveTextAsync(new Regex("^Orders moved to column"));
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Live).ToHaveTextAsync("Move of Orders canceled.");
        await ExpectPlace("orders", 4, 5, 4, 2);
        await Assertions.Expect(orders).ToBeFocusedAsync();
        await Assertions.Expect(Saves).ToHaveTextAsync("Layouts saved: 1");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_step_buttons_move_a_block_with_single_taps_and_Done_drops_it(string mode)
    {
        await Open(mode, Slug);
        await Arrange();

        await Handle("Churn").ClickAsync();
        await Assertions.Expect(Live).ToHaveTextAsync("Churn picked up.");
        var block = Block("churn");
        await block.GetByRole(AriaRole.Button, new() { Name = "Move left" }).ClickAsync();
        await Assertions.Expect(Live).ToHaveTextAsync("Churn moved to column 8, row 3.");
        await block.GetByRole(AriaRole.Button, new() { Name = "Narrower" }).ClickAsync();
        await Assertions.Expect(Live).ToHaveTextAsync("Churn resized to 3 columns by 2 rows.");
        await ExpectPlace("churn", 7, 2, 3, 2);
        // Its MinW is 3: one more tap leaves it as it is.
        await block.GetByRole(AriaRole.Button, new() { Name = "Narrower" }).ClickAsync();
        await ExpectPlace("churn", 7, 2, 3, 2);

        await block.Locator("[data-slot=dashboard-grid-done]").ClickAsync();
        await Assertions.Expect(Live).ToHaveTextAsync("Churn dropped at column 8, row 3.");
        await Assertions.Expect(block.Locator("[data-slot=dashboard-grid-tool]")).ToHaveCountAsync(0);
        await Assertions.Expect(Saves).ToHaveTextAsync("Layouts saved: 1");

        // Reset goes back to the first arrangement.
        await Example.GetByTestId("dashboard-layout-reset").ClickAsync();
        await ExpectPlace("churn", 8, 2, 4, 2);
        await Assertions.Expect(Example.GetByTestId("dashboard-layout-json")).ToHaveTextAsync(new Regex("^Not arranged yet"));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_pointer_drags_a_block_and_the_DOM_and_Tab_order_follow_the_new_layout(string mode)
    {
        await Open(mode, Slug);
        await Arrange();
        Assert.Equal(["status", "revenue", "orders", "churn", "trend", "products"], await Order());

        // Drag the handle of Churn to the first column, a step at a time as a hand does.
        var handle = Handle("Churn");
        await handle.ScrollIntoViewIfNeededAsync();
        var box = (await handle.BoundingBoxAsync())!;
        var grid = (await Example.Locator("[data-slot=dashboard-grid]").BoundingBoxAsync())!;
        float x = box.X + box.Width / 2, y = box.Y + box.Height / 2;
        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        var target = x - (box.X - grid.X) - 4;
        for (var step = 1; step <= 12; step++) await Page.Mouse.MoveAsync(x + (target - x) * step / 12, y, new() { Steps = 2 });
        await ExpectPlace("churn", 0, 2, 4, 2);
        await Page.Mouse.UpAsync();

        await Assertions.Expect(Live).ToHaveTextAsync("Churn dropped at column 1, row 3.");
        await Assertions.Expect(Saves).ToHaveTextAsync("Layouts saved: 1");
        // The blocks are in the DOM in the reading order of the layout: by row, then column.
        // Churn crossed Orders on its way, which stays where it was: only Revenue, in the place Churn was dropped on, moves, to the place Churn left.
        await ExpectPlace("orders", 4, 2, 4, 2);
        await ExpectPlace("revenue", 8, 2, 4, 2);
        Assert.Equal(["status", "churn", "orders", "revenue", "trend", "products"], await Order());

        // So the Tab order follows the layout: from Churn to Orders, then Revenue.
        await handle.FocusAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Handle("Orders")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Handle("Revenue")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        // The chart of the next block takes the focus itself, before the handle of its block.
        await Assertions.Expect(Block("trend").Locator(":focus")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task A_static_page_draws_the_blocks_without_handles()
    {
        await Open("ssr", Slug);

        await Assertions.Expect(Items).ToHaveCountAsync(6);
        await Assertions.Expect(Example.Locator("[data-slot=dashboard-grid-handle]")).ToHaveCountAsync(0);
        Assert.Equal(["status", "revenue", "orders", "churn", "trend", "products"], await Order());
        await Assertions.Expect(Example.GetByTestId("dashboard-layout-json")).ToHaveTextAsync(new Regex("^Not arranged yet"));
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_grid_being_arranged_has_no_accessibility_violations(string mode)
    {
        await Open(mode, Slug);
        await Arrange();
        await Handle("Revenue").ClickAsync();
        await Assertions.Expect(Block("revenue").Locator("[data-slot=dashboard-grid-tool]")).ToHaveCountAsync(8);

        await AssertNoAccessibilityViolations();
    }
}
