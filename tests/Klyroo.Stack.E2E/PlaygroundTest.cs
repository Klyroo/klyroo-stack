using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

namespace Klyroo.Stack.E2E;

public abstract class PlaygroundTest(PlaygroundServer server) : IAsyncLifetime
{
    public static TheoryData<string> AllModes => new("ssr", "server", "wasm", "auto");
    public static TheoryData<string> InteractiveModes => new("server", "wasm", "auto");

    public static readonly string[] Components =
    [
        "button", "badge", "avatar", "card", "alert", "input", "textarea", "checkbox", "switch", "radio-group", "select", "form-field",
        "modal", "popover", "tooltip", "dropdown-menu", "toast", "tabs", "accordion", "table", "data-list", "data-list-filters", "data-list-filter-panel", "data-list-facets", "data-list-selection", "data-list-empty",
        "infinite-scroll", "select-menu", "input-menu", "listbox", "command-palette",
    ];

    /// <summary>Types a text into a field character by character, each with the input event of a keystroke, all in one task of the page: no pause between them. Keys sent one by one from the test process
    /// can be held apart past a debounce when the machine is busy (the test process is starved, not the page), and the field then rightly reports twice.
    /// With <paramref name="thenNavigateTo"/>, the same task then sends the router to that query, so the text is still in its pause when the address changes.</summary>
    protected static async Task TypeInOneTask(ILocator field, string text, string? thenNavigateTo = null, string? thenPress = null)
    {
        await field.FocusAsync();
        await field.EvaluateAsync(
            """
            (input, [text, query, key]) => {
              const set = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set;
              for (const character of text) {
                set.call(input, input.value + character);
                input.dispatchEvent(new InputEvent('input', { bubbles: true, data: character, inputType: 'insertText' }));
              }
              if (key) input.dispatchEvent(new KeyboardEvent('keydown', { bubbles: true, cancelable: true, key }));
              if (query) Blazor.navigateTo(location.pathname + query);
            }
            """,
            new[] { text, thenNavigateTo, thenPress });
    }

    /// <summary>
    /// Starts writing down every text the live region of a menu announces, and whether its list is busy at that moment. A loading state lasts as long
    /// as the source takes (400 ms in the examples): read it with a polling assertion and a busy machine can starve the test process past it, so the
    /// page keeps the record and <see cref="ExpectAnnounced"/> reads it afterwards.
    /// </summary>
    protected static Task RecordAnnouncements(ILocator menu) => menu.EvaluateAsync(
        """
        menu => {
          const seen = menu.__announced = [];
          const read = () => {
            const announcer = menu.querySelector('[data-slot=announcer]');
            const list = menu.querySelector('[role=listbox]');
            if (announcer) seen.push({ text: announcer.textContent.trim(), busy: list?.getAttribute('aria-busy') === 'true' });
          };
          read();
          new MutationObserver(read).observe(menu, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: ['aria-busy'] });
        }
        """);

    /// <summary>Waits until the menu recorded by <see cref="RecordAnnouncements"/> has announced <paramref name="text"/> while its list was busy.</summary>
    protected static async Task ExpectAnnounced(ILocator menu, string text)
    {
        for (var deadline = DateTime.UtcNow.AddSeconds(10); ; await Task.Delay(50, TestContext.Current.CancellationToken))
        {
            if (await menu.EvaluateAsync<bool>("(menu, text) => menu.__announced.some(a => a.text === text && a.busy)", text)) return;
            Assert.True(DateTime.UtcNow < deadline, $"the menu never announced \"{text}\" while its list was busy");
        }
    }

    public static TheoryData<string, string> EveryPageInEveryMode()
    {
        var data = new TheoryData<string, string>();
        foreach (var component in Components)
        {
            foreach (var mode in new[] { "ssr", "server", "wasm", "auto" }) data.Add(component, mode);
        }
        return data;
    }

    /// <summary>
    /// A popover of the top layer cannot be scrolled to, and one taller than the room around its trigger runs out of the window: the trigger goes to the top of the screen first, so the
    /// whole panel fits below it. The jump is instant: the documentation site scrolls smoothly (<c>scroll-behavior</c> on the page), so a plain <c>scrollIntoView</c> is still moving
    /// when the next line opens the panel, which is then placed against a trigger that has not arrived (or that the click's own scroll leaves halfway), and its buttons end below the window.
    /// </summary>
    protected static Task ToTop(ILocator trigger) => trigger.EvaluateAsync("e => e.scrollIntoView({ block: 'start', behavior: 'instant' })");

    protected string BaseUrl => server.BaseUrl;

    /// <summary>True when the docs host started its template demos and every one answers.</summary>
    protected bool TemplatesReady => server.TemplatesReady;

    /// <summary>chromium, firefox or webkit.</summary>
    protected string BrowserName => server.Browser.BrowserType.Name;

    protected IPage Page { get; private set; } = default!;
    private IBrowserContext _context = default!;

    public async ValueTask InitializeAsync()
    {
        _context = await server.Browser.NewContextAsync(new() { BaseURL = server.BaseUrl });
        Page = await _context.NewPageAsync();
        await ThrottleCpu(Page);
        Trace(Page);
    }

    private readonly List<string> _trace = [];
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

    /// <summary>
    /// KLYROO_E2E_TRACE=folder keeps, for each failed test, what its page did (navigations, console, errors, failed requests, circuit frames)
    /// in a file of that folder: the first thing to read when a timeout shows up once in a full run.
    /// </summary>
    private void Trace(IPage page)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KLYROO_E2E_TRACE"))) return;
        void Add(string what) { lock (_trace) _trace.Add($"{_clock.ElapsedMilliseconds,7} {what}"); }
        page.FrameNavigated += (_, f) => { if (f == page.MainFrame) Add("navigated " + f.Url); };
        page.Console += (_, m) => Add($"console.{m.Type} {m.Text}");
        page.PageError += (_, e) => Add("pageerror " + e);
        page.RequestFailed += (_, r) => Add($"requestfailed {r.Url} {r.Failure}");
        page.Response += (_, r) => { if (r.Status >= 400) Add($"response {r.Status} {r.Url}"); };
        page.Request += (_, r) => { if (r.Url.Contains("_framework/dotnet.native") || r.Url.EndsWith(".wasm") || r.Url.Contains("_blazor/negotiate") || r.Url.Contains("blazor.web.js")) Add($"request {r.Url}"); };
        page.WebSocket += (_, ws) =>
        {
            Add("websocket opened " + ws.Url);
            ws.FrameSent += (_, f) => Add($"ws> {Shorten(f.Text)}");
            ws.FrameReceived += (_, f) => Add($"ws< {Shorten(f.Text)}");
            ws.Close += (_, _) => Add("websocket closed");
        };
    }

    private static string Shorten(string? text) => text is null ? "(binary)" : text.Length > 160 ? text[..160] : text;

    private void SaveTrace()
    {
        var folder = Environment.GetEnvironmentVariable("KLYROO_E2E_TRACE");
        if (string.IsNullOrEmpty(folder) || TestContext.Current.TestState?.Result != TestResult.Failed) return;
        Directory.CreateDirectory(folder);
        var name = string.Concat(TestContext.Current.Test?.TestDisplayName.Select(c => char.IsLetterOrDigit(c) ? c : '_') ?? "test");
        lock (_trace) File.WriteAllLines(Path.Combine(folder, name + ".txt"), _trace);
    }

    /// <summary>
    /// KLYROO_E2E_CPU_THROTTLE=4 slows the page's CPU (Chromium only) by that factor, the way a loaded CI machine does: a timing
    /// assumption of a test shows up deterministically instead of once in a full run.
    /// </summary>
    protected static async Task ThrottleCpu(IPage page)
    {
        if (!double.TryParse(Environment.GetEnvironmentVariable("KLYROO_E2E_CPU_THROTTLE"), System.Globalization.CultureInfo.InvariantCulture, out var rate) || rate <= 1) return;
        var session = await page.Context.NewCDPSessionAsync(page);
        await session.SendAsync("Emulation.setCPUThrottlingRate", new Dictionary<string, object> { ["rate"] = rate });
    }

    public async ValueTask DisposeAsync()
    {
        SaveTrace();
        foreach (var extra in _extraContexts) await extra.DisposeAsync();
        await _context.DisposeAsync();
    }

    private readonly List<IBrowserContext> _extraContexts = [];

    /// <summary>A browser context with its own options, disposed with the test.</summary>
    protected async Task<IBrowserContext> NewContext(BrowserNewContextOptions options)
    {
        options.BaseURL ??= server.BaseUrl;
        var context = await server.Browser.NewContextAsync(options);
        _extraContexts.Add(context);
        return context;
    }

    /// <summary>A page of a browser that reports an Apple platform, where the "mod" of a shortcut is the command key.</summary>
    protected async Task<IPage> NewApplePage()
    {
        var context = await server.Browser.NewContextAsync(new() { BaseURL = server.BaseUrl });
        _extraContexts.Add(context);
        await context.AddInitScriptAsync("Object.defineProperty(navigator, 'platform', { get: () => 'MacIntel' });");
        return await context.NewPageAsync();
    }

    /// <summary>
    /// Waits until the browser context holds a cookie with that value. A <c>document.cookie</c> write reaches the
    /// context's cookie store asynchronously (Chromium's network process), so reading it once can see the old value.
    /// </summary>
    protected async Task ExpectCookie(string name, string expected)
    {
        string? actual = null;
        for (var deadline = DateTime.UtcNow.AddSeconds(5); DateTime.UtcNow < deadline; await Task.Delay(50))
        {
            actual = (await Page.Context.CookiesAsync()).FirstOrDefault(c => c.Name == name)?.Value;
            if (actual == expected) return;
        }
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// A page of a browser whose language is <paramref name="browserLocale"/> (what the WebAssembly runtime starts from) and
    /// that sends <paramref name="acceptLanguage"/> to the server, with no culture cookie.
    /// </summary>
    protected async Task<IPage> NewPage(string acceptLanguage, string browserLocale)
    {
        var context = await server.Browser.NewContextAsync(new()
        {
            BaseURL = server.BaseUrl,
            ExtraHTTPHeaders = new Dictionary<string, string> { ["Accept-Language"] = acceptLanguage },
        });
        _extraContexts.Add(context);
        // The language of the browser, which the WebAssembly runtime starts from (a Locale option would replace the header).
        await context.AddInitScriptAsync($"Object.defineProperty(navigator, 'language', {{ get: () => '{browserLocale}' }}); Object.defineProperty(navigator, 'languages', {{ get: () => ['{browserLocale}'] }});");
        return await context.NewPageAsync();
    }

    /// <summary>
    /// Holds back the render batches the server sends over the circuit of the page by <paramref name="milliseconds"/> (in order), and lets the other messages through at once.
    /// This is what a loaded server does for real: a batch is sent when the browser acknowledged the previous one, while a JavaScript call a component makes right after
    /// rendering goes out immediately, so the call can reach the browser before the DOM it was meant to follow. Call it before the page opens a circuit.
    /// Returns what waits until every batch held back so far was delivered and the browser has run its next frame, so a test can look at the page right after a late render.
    /// </summary>
    protected static async Task<Func<Task>> DelayRenderBatches(IPage page, int milliseconds)
    {
        var marker = System.Text.Encoding.ASCII.GetBytes("JS.RenderBatch");
        // The focus the router's FocusOnNavigate gives the h1 after the first interactive render is a JavaScript call like the others: held in the same order.
        var focus = System.Text.Encoding.ASCII.GetBytes("focusBySelector");
        Task tail = Task.CompletedTask;
        await page.RouteWebSocketAsync(new System.Text.RegularExpressions.Regex("/_blazor"), route =>
        {
            var server = route.ConnectToServer();
            server.OnMessage(frame =>
            {
                var binary = frame.Binary;
                if (binary is not null && (binary.AsSpan().IndexOf(marker) >= 0 || binary.AsSpan().IndexOf(focus) >= 0))
                {
                    lock (marker)
                    {
                        tail = tail.ContinueWith(async _ =>
                        {
                            await Task.Delay(milliseconds);
                            route.Send(binary);
                        }, TaskScheduler.Default).Unwrap();
                    }
                }
                else if (binary is not null) route.Send(binary);
                else route.Send(frame.Text!);
            });
        });
        return async () =>
        {
            Task pending;
            lock (marker) pending = tail;
            await pending;
            await page.EvaluateAsync("() => new Promise((resolve) => requestAnimationFrame(() => setTimeout(resolve, 0)))");
        };
    }

    /// <summary>
    /// Waits until the address of the page satisfies a JavaScript expression of <c>url</c> (a <c>URL</c>), checked in the page, polled until it
    /// holds. <c>Page.WaitForURLAsync</c> is not used for an address that changes without a load (pushState, an enhanced navigation, the
    /// interactive router): it reads the address the client last heard about, then starts listening for the next navigation, and a navigation that
    /// lands between the two is lost, so the wait ends on a timeout although the address is the expected one.
    /// </summary>
    protected Task WaitForUrl(string expression, float timeout = 15_000) => Page.WaitForUrlAsync(expression, timeout);

    /// <summary>Waits until the query of the address, decoded (what a user shares: the comma of a list is written %2C or not), is exactly <paramref name="expected"/>.</summary>
    protected Task WaitForQuery(string expected, float timeout = 15_000) =>
        Page.WaitForFunctionAsync("expected => decodeURIComponent(location.search) === expected", expected, new() { Timeout = timeout });

    /// <summary>Waits until the query of the address, as written, is exactly <paramref name="expected"/>.</summary>
    protected Task WaitForRawQuery(string expected, float timeout = 15_000) =>
        Page.WaitForFunctionAsync("expected => location.search === expected", expected, new() { Timeout = timeout });

    /// <summary>Waits until the decoded query of the address contains <paramref name="part"/>.</summary>
    protected Task WaitForQueryContaining(string part, float timeout = 15_000) =>
        Page.WaitForFunctionAsync("part => decodeURIComponent(location.search).includes(part)", part, new() { Timeout = timeout });

    /// <summary>
    /// How long a page of <paramref name="mode"/> may take to become interactive. WebAssembly first downloads and starts the .NET
    /// runtime, which on a machine running many browsers at once takes well over the 30 s a circuit needs: wasm gets 90 s.
    /// KLYROO_E2E_TIME_SCALE (2 on a slow runner, for example) multiplies both. A page that never becomes interactive still fails.
    /// </summary>
    internal static float InteractiveTimeout(string mode) => (mode == "wasm" ? 90_000f : 30_000f) * TimeScale;

    private static float TimeScale =>
        float.TryParse(Environment.GetEnvironmentVariable("KLYROO_E2E_TIME_SCALE"), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var scale) && scale > 0 ? scale : 1f;

    /// <summary>Opens a page and waits until it can be used in its mode.</summary>
    protected Task Open(string mode, string component, string query = "") => Open(Page, mode, component, query);

    protected static async Task Open(IPage page, string mode, string component, string query = "")
    {
        await page.GotoAsync($"/{mode}/components/{component}{query}");
        // Klyroo's browser side is loaded by blazor.web.js in every mode, static included.
        await page.WaitForFunctionAsync("() => !!customElements.get('kly-popover')");
        if (mode != "ssr")
        {
            await Assertions.Expect(page.GetByTestId("renderer")).ToHaveAttributeAsync("data-interactive", "true", new() { Timeout = InteractiveTimeout(mode) });
            // The router's FocusOnNavigate moves the focus to the h1 with a JavaScript call that follows the first interactive render
            // (the app's own, a few tens of milliseconds later, or much later on a loaded server). A field focused before it loses the
            // focus, and the keys typed next go to the heading. The page is settled once the h1 has the focus.
            await page.WaitForFunctionAsync("() => !document.querySelector('h1') || document.activeElement === document.querySelector('h1')", null, new() { Timeout = 30_000 });
        }
    }

    /// <summary>
    /// Opens a guide page (/docs/...). Guides run in Auto: the head outlet renders the title again once the page is
    /// interactive, so a scan made before that can see an empty title. Waits for the interactive render and the title.
    /// </summary>
    protected async Task OpenGuide(string path)
    {
        await Page.GotoAsync(path);
        await Assertions.Expect(Page.Locator("main#main")).ToHaveAttributeAsync("data-interactive", "true", new() { Timeout = 30_000 });
        await Page.WaitForFunctionAsync("() => !!customElements.get('kly-popover') && document.title.length > 0");
    }

    protected async Task AssertNoAccessibilityViolations()
    {
        // The head outlet renders the title again when a page turns interactive (WebAssembly can do it late on a busy
        // machine): a scan in that window reports an empty <title> the page does not really have.
        await Page.WaitForFunctionAsync("() => document.title.length > 0");
        // A color mode switch or a hover is a transition of colors (transition-colors, 150ms): a scan in the middle of one reads colors that blend the two
        // modes and reports a contrast no visitor sees. Scan the settled page (the looping animations of a marquee or a spinner are not transitions).
        await Page.WaitForFunctionAsync("() => document.getAnimations().every((animation) => !(animation instanceof CSSTransition) || animation.playState !== 'running')");
        var result = await Page.RunAxe();
        var violations = result.Violations
            .SelectMany(v => v.Nodes.Select(n => $"{v.Id}: {n.Html} -> {string.Join("; ", n.Any.Select(c => c.Message))}"))
            .ToList();
        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }
}
