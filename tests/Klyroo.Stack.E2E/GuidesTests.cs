namespace Klyroo.Stack.E2E;

/// <summary>
/// Klyroo.Guides in a real browser, on <c>/components/guide-provider</c> and <c>/components/guide-checklist</c>: what the unit tests cannot see is where the hole
/// of the mask and the card end up, where the focus goes, what the pointer can reach, and that the progress is still there after a reload.
/// </summary>
public class GuidesTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Guide => Page.Locator("[data-slot=guide]");
    private ILocator Card => Page.Locator("[data-slot=guide-card]");
    private ILocator Title => Page.Locator("[data-slot=guide-title]");
    private ILocator Highlight => Page.Locator("[data-slot=guide-highlight]");
    private ILocator Next => Page.Locator("[data-slot=guide-next]");
    private ILocator Back => Page.Locator("[data-slot=guide-back]");

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private ILocator Target(string name) => Page.Locator($"[data-guide='{name}']");

    private async Task ExpectStep(string title)
    {
        // The first step waits for the stored progress, which waits for the script of the library: a busy machine needs more than the default 5 s to download it.
        await Assertions.Expect(Title).ToHaveTextAsync(title, new() { Timeout = 20_000 });
        await Assertions.Expect(Card).ToBeVisibleAsync();
    }

    /// <summary>Waits until the highlight surrounds the target, then checks that the card is inside the window and does not cover it.</summary>
    private async Task ExpectAround(string target)
    {
        await Assertions.Expect(Highlight).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync(
            """
            (name) => {
              const box = (selector) => document.querySelector(selector).getBoundingClientRect();
              const [target, hole, card] = [box(`[data-guide='${name}']`), box('[data-slot=guide-highlight]'), box('[data-slot=guide-card]')];
              const near = (a, b) => Math.abs(a - b) <= 12;
              const around = near(target.left, hole.left) && near(target.right, hole.right) && near(target.top, hole.top) && near(target.bottom, hole.bottom);
              const inside = card.left >= 0 && card.top >= 0 && card.right <= innerWidth && card.bottom <= innerHeight;
              const apart = card.right <= target.left || card.left >= target.right || card.bottom <= target.top || card.top >= target.bottom;
              return around && inside && apart;
            }
            """, target);
    }

    [Theory, MemberData(nameof(InteractiveModes))]
    public async Task A_tour_shows_each_step_beside_its_target_and_gives_the_focus_back(string mode)
    {
        await Open(mode, "guide-provider");
        var start = Button("Show me around");
        await start.ClickAsync();

        await ExpectStep("Welcome");
        await Assertions.Expect(Highlight).ToBeHiddenAsync();
        await Assertions.Expect(Back).ToHaveCountAsync(0);

        await Next.ClickAsync();
        await ExpectStep("Create an invoice");
        await ExpectAround("tour-new");

        await Next.ClickAsync();
        await ExpectStep("Follow them here");
        await ExpectAround("tour-list");

        await Back.ClickAsync();
        await ExpectStep("Create an invoice");
        await Next.ClickAsync();
        await ExpectStep("Follow them here");
        await Assertions.Expect(Next).ToHaveTextAsync("Done");
        await Next.ClickAsync();

        await Assertions.Expect(Guide).ToHaveCountAsync(0);
        await Assertions.Expect(start).ToBeFocusedAsync();
    }

    [Fact]
    public async Task The_keyboard_stays_in_the_card_and_Escape_closes_the_guide()
    {
        await Open("server", "guide-provider");
        await Button("Show me around").ClickAsync();
        await ExpectStep("Welcome");
        await Page.WaitForFunctionAsync("() => document.activeElement?.closest('[data-slot=guide-card]')");
        for (var i = 0; i < 5; i++)
        {
            await Page.Keyboard.PressAsync("Tab");
            Assert.True(await Page.EvaluateAsync<bool>("() => !!document.activeElement?.closest('[data-slot=guide-card]')"), $"Tab {i + 1} left the card");
        }

        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Guide).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task The_page_behind_a_step_with_a_Next_button_cannot_be_used()
    {
        await Open("server", "guide-provider");
        await Button("Show me around").ClickAsync();
        await ExpectStep("Welcome");
        await Next.ClickAsync();
        await ExpectStep("Create an invoice");
        await ExpectAround("tour-new");

        var reached = await Target("tour-new").EvaluateAsync<bool>(
            "e => { const r = e.getBoundingClientRect(); return e.contains(document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2)); }");
        Assert.False(reached);
    }

    [Theory, MemberData(nameof(InteractiveModes))]
    public async Task A_click_on_the_target_then_a_saved_form_move_the_guide_on(string mode)
    {
        await Open(mode, "guide-provider");
        await Button("Teach me").ClickAsync();
        await ExpectStep("Open the form");
        await ExpectAround("action-open");
        await Assertions.Expect(Next).ToHaveCountAsync(0);

        // A real click at the place of the target: it has to go through the hole of the mask.
        await Target("action-open").ClickAsync();
        await ExpectStep("Name the customer and save");
        await ExpectAround("action-form");

        await Target("action-form").GetByLabel("Name of the customer").FillAsync("Ada");
        await Target("action-form").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(Guide).ToHaveCountAsync(0);
        await Assertions.Expect(Page.GetByText("Ada is saved.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_page_that_moves_the_focus_when_a_step_opens_does_not_keep_it()
    {
        await Open("server", "guide-provider");
        await Button("Teach me").ClickAsync();
        await ExpectStep("Open the form");
        await Assertions.Expect(Card).ToBeFocusedAsync();

        // What FocusOnNavigate does after the guide led to another page.
        await Page.Locator("h1").First.EvaluateAsync("h1 => { h1.tabIndex = -1; h1.focus(); }");
        await Assertions.Expect(Card).ToBeFocusedAsync();
    }

    [Fact]
    public async Task The_target_comes_back_into_view_when_the_window_gets_smaller()
    {
        await Open("server", "guide-provider");
        await Button("Show me around").ClickAsync();
        await ExpectStep("Welcome");
        await Next.ClickAsync();
        await ExpectStep("Create an invoice");
        await ExpectAround("tour-new");

        // A phone that turns, with the target at the bottom of the screen: in landscape, that place is below the window.
        await Page.SetViewportSizeAsync(412, 915);
        await Target("tour-new").EvaluateAsync("e => e.scrollIntoView({ block: 'end', behavior: 'instant' })");
        await ExpectAround("tour-new");
        await Page.SetViewportSizeAsync(915, 412);
        await Assertions.Expect(Target("tour-new")).ToBeInViewportAsync(new() { Ratio = 1 });
    }

    [Theory, MemberData(nameof(InteractiveModes))]
    public async Task The_checklist_remembers_what_is_done_after_a_reload(string mode)
    {
        await Open(mode, "guide-checklist");
        var done = Page.Locator("[data-slot=guide-checklist-item][data-status=completed]");
        await Assertions.Expect(done).ToHaveCountAsync(0);

        var second = Page.Locator("[data-slot=guide-checklist-item]").Nth(1);
        await second.GetByRole(AriaRole.Button).ClickAsync();
        await ExpectStep("Turn the summary on or off");
        await Next.ClickAsync();
        await Assertions.Expect(Guide).ToHaveCountAsync(0);
        await Assertions.Expect(done).ToHaveCountAsync(1);

        await Open(mode, "guide-checklist");
        await Assertions.Expect(done).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task An_open_step_has_no_accessibility_violation()
    {
        await Open("server", "guide-provider");
        await Button("Show me around").ClickAsync();
        await ExpectStep("Welcome");
        await AssertNoAccessibilityViolations();
        await Next.ClickAsync();
        await ExpectStep("Create an invoice");
        await ExpectAround("tour-new");
        await AssertNoAccessibilityViolations();
    }
}
