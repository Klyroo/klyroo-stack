using Klyroo.Hotkey;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class KlyrooLibraryDocs
{
    private static LibraryDocTree BuildHotkey() => new(
        "hotkey", "Klyroo.Hotkey", "#c25934",
        [
            // =========================================================================
            // GROUP 1: GETTING STARTED
            // =========================================================================
            new("", "Introduction & How It Works", "Getting Started",
                "Server-side .NET 11 NativeAOT client and constant-time HMAC-SHA256 webhook verifier for Hotkey persistent cloud browsers, human-in-the-loop sign-in handoffs, and embedded views.",
                [
                    new("overview", "What is Klyroo.Hotkey?",
                        Paragraphs:
                        [
                            "AI agents and backend automations regularly hit portals that require MFA, SSO, CAPTCHAs, or persistent authenticated browser profiles. Shipping credentials to browsers or maintaining brittle headless Chromium farms introduces operational and security risk.",
                            "Klyroo.Hotkey provides a zero-reflection, NativeAOT server-side .NET 11 SDK for the Hotkey cloud browser API: provision one durable cloud browser per user, request a short-lived human handoff link when interactive login is needed, embed a live browser view safely, and resume backend workflows only after verifying signed webhooks in constant time."
                        ]),
                    new("lifecycle", "The 5-Step Server Workflow",
                        TableHeaders: ["Step", "API", "What Happens"],
                        TableRows:
                        [
                            new("1. Register", "builder.Services.AddKlyrooHotkey(...)", "Wires a hardened SocketsHttpHandler (AllowAutoRedirect=false, UseCookies=false, 32 KiB header cap, 10s connect timeout) and typed HotkeyClient."),
                            new("2. Provision", "hotkey.GetOrCreateBrowserAsync(new BrowserCreate(...))", "Creates or reconciles one persistent cloud browser per ExternalId with frozen-body Idempotency-Key retries."),
                            new("3. Handoff", "hotkey.CreateAskAsync(new AskCreate(...))", "Generates a short-lived interactive link (ask.Link) so the signed-in user completes MFA or login directly."),
                            new("4. Embed", "hotkey.CreateEmbedAsync(new EmbedCreate(...))", "Creates a scoped interactive or read-only embedded session link for your Blazor or MAUI client."),
                            new("5. Resume", "HotkeyWebhook.VerifyAndRead(rawBody, sig, secret)", "Authenticates the raw UTF-8 webhook body via ±300s timestamp window + constant-time HMAC-SHA256 before deserializing HotkeyEvent.")
                        ]),
                    new("package", "Single Server-Side NativeAOT Package",
                        TableHeaders: ["Package", "Primary Exports", "Compatibility"],
                        TableRows:
                        [
                            new("Klyroo.Hotkey", "HotkeyClient, HotkeyWebhook, HotkeyException, AddKlyrooHotkey(), HotkeyBrowser, HotkeyAsk, HotkeyEmbed, HotkeyEvent, HotkeyJsonContext", ".NET 11 · IsAotCompatible=true · IsTrimmable=true · Server-Side Only")
                        ],
                        Callout: "Never ship Hotkey API keys or webhook signing secrets to Blazor WebAssembly, JavaScript, or .NET MAUI client binaries. Keep Klyroo.Hotkey behind an authenticated backend or BFF.")
                ]),

            new("installation", "Installation & Setup", "Getting Started",
                "Install Klyroo.Hotkey in your ASP.NET Core server or worker project and bind your server-side API key via AddKlyrooHotkey.",
                [
                    new("install", "1. Install the Package",
                        CodeSamples:
                        [
                            new("Terminal", "dotnet add package Klyroo.Hotkey --prerelease")
                        ]),
                    new("di", "2. Register with AddKlyrooHotkey",
                        Paragraphs: ["Store your workspace API key in user secrets, environment variables, or a secret manager (for example Hotkey:ApiKey) and register the typed client once in Program.cs:"],
                        CodeSamples:
                        [
                            new("Program.cs", """
                                using Klyroo.Hotkey;

                                var builder = WebApplication.CreateBuilder(args);

                                builder.Services.AddKlyrooHotkey(sp =>
                                    sp.GetRequiredService<IConfiguration>()["Hotkey:ApiKey"]
                                        ?? throw new InvalidOperationException("Missing Hotkey:ApiKey"));

                                var app = builder.Build();
                                """)
                        ]),
                    new("transport-defaults", "Hardened SocketsHttpHandler Defaults",
                        TableHeaders: ["Setting", "Value", "Security / Reliability Purpose"],
                        TableRows:
                        [
                            new("AllowAutoRedirect", "false", "Prevents Authorization Bearer header leakage across HTTP redirects."),
                            new("UseCookies", "false", "Eliminates cross-tenant ambient cookie state in pooled HTTP handlers."),
                            new("MaxResponseHeadersLength", "32 (KiB)", "Caps header memory usage against oversized upstream responses."),
                            new("PooledConnectionLifetime", "2 minutes", "Rotates DNS/TCP pools cleanly without socket exhaustion."),
                            new("ConnectTimeout", "10 seconds", "Fails fast on unreachable network paths while allowing bounded retries.")
                        ])
                ]),

            // =========================================================================
            // GROUP 2: BROWSERS, HANDOFFS & EMBEDS
            // =========================================================================
            new("browsers-and-handoffs", "Browsers, Handoffs & Embeds", "Core API",
                "Provision durable per-user browsers idempotently, request human sign-in handoffs, and issue scoped embed URLs.",
                [
                    new("provision", "Idempotent Browser Provisioning",
                        Paragraphs: ["Use GetOrCreateBrowserAsync with a stable server-derived ExternalId and deterministic idempotencyKey. If Hotkey returns 409 Conflict (browser_exists), HotkeyClient fetches the existing browser and verifies ExternalId ownership before returning it."],
                        CodeSamples:
                        [
                            new("ProvisionBrowser.cs", """
                                var browser = await hotkey.GetOrCreateBrowserAsync(
                                    new BrowserCreate(
                                        ExternalId: userId,
                                        TimeZone: "Europe/Paris",
                                        Languages: ["fr-FR"]),
                                    idempotencyKey: $"provision:{userId}",
                                    cancellationToken: ct);
                                """)
                        ]),
                    new("handoff", "Human-in-the-Loop Sign-In Handoffs (Asks)",
                        Paragraphs: ["When automation reaches an interactive login, MFA challenge, or consent screen, call CreateAskAsync and return only ask.Link to the authenticated user that owns the browser."],
                        CodeSamples:
                        [
                            new("CreateAsk.cs", """
                                var ask = await hotkey.CreateAskAsync(
                                    new AskCreate(
                                        Browser: browser.Id,
                                        Reason: "Sign in to your reporting portal",
                                        Url: new Uri("https://reports.example.com/sign-in"),
                                        TimeoutMinutes: 15,
                                        SaveSignIn: true),
                                    idempotencyKey: $"ask:{operationId}",
                                    cancellationToken: ct);
                                """)
                        ]),
                    new("embeds", "Live Browser Embeds & Pagination",
                        CodeSamples:
                        [
                            new("EmbedAndEnumerate.cs", """
                                // Short-lived live embed ("view" or "interact")
                                var embed = await hotkey.CreateEmbedAsync(
                                    browser.Id,
                                    new EmbedCreate(Origins: ["https://app.example.com"], Mode: "view"),
                                    idempotencyKey: $"embed:{operationId}",
                                    cancellationToken: ct);

                                // Cursor-paginated async streaming with infinite-loop cursor guard
                                await foreach (var b in hotkey.EnumerateBrowsersAsync(cancellationToken: ct))
                                {
                                    Console.WriteLine($"{b.Id} ({b.State})");
                                }
                                """)
                        ])
                ]),

            // =========================================================================
            // GROUP 3: WEBHOOKS & SECURITY
            // =========================================================================
            new("webhooks-and-security", "Webhooks & Security Hardening", "Security",
                "Authenticate raw webhook payloads with HotkeyWebhook.VerifyAndRead, enforce strict identifier validation, and prevent replay or injection attacks.",
                [
                    new("verify", "Constant-Time HMAC-SHA256 Webhook Verification",
                        Paragraphs:
                        [
                            "Hotkey signs webhook deliveries as t=<unix_seconds>,v1=<hex_hmac_sha256> over \"<timestamp>.<raw_utf8_body>\".",
                            "HotkeyWebhook.VerifyAndRead parses the timestamp without allocations, rejects timestamps outside ±300 seconds, computes HMAC-SHA256 using IncrementalHash with stackalloc buffers, zeroes secret bytes in a finally block, compares digests via CryptographicOperations.FixedTimeEquals, and only then deserializes HotkeyEvent using the source-generated HotkeyJsonContext."
                        ],
                        CodeSamples:
                        [
                            new("WebhookEndpoint.cs", """
                                app.MapPost("/webhooks/hotkey", async (HttpRequest request, IConfiguration config, CancellationToken ct) =>
                                {
                                    // Bound body size before buffering (e.g. 256 KiB max)
                                    using var buffer = new MemoryStream();
                                    await request.Body.CopyToAsync(buffer, ct);

                                    var signature = request.Headers["X-Hotkey-Signature"].ToString();
                                    var secret = config["Hotkey:WebhookSecret"]!;

                                    var evt = HotkeyWebhook.VerifyAndRead(buffer.ToArray(), signature, secret);
                                    if (evt is null)
                                        return Results.Unauthorized();

                                    // Deduplicate using evt.Id before resuming workflows
                                    return Results.Ok();
                                });
                                """)
                        ]),
                    new("hardening", "Built-In Security Guardrails",
                        TableHeaders: ["Vector", "Defense in Klyroo.Hotkey", "Outcome"],
                        TableRows:
                        [
                            new("Path Traversal", "Id() rejects '/', '\\\\', '..', '?', '#', control chars and non-URL-safe segments", "Throws ArgumentException before any HTTP request is created."),
                            new("Header Injection (CRLF)", "ValidateHeaderToken() rejects CR/LF, whitespace and non-ASCII chars in API keys and idempotency keys", "Prevents header splitting at construction and request time."),
                            new("Timing / Replay Attacks", "±300s timestamp tolerance + CryptographicOperations.FixedTimeEquals + ZeroMemory", "Tampered, replayed, or malformed signatures return null without throwing."),
                            new("Oversized Error Bodies", "Bounded 64 KiB error response reader in HotkeyClient.Transport", "Prevents memory amplification from malformed error payloads."),
                            new("Cursor Stalling", "EnumerateBrowsersAsync throws InvalidDataException if NextCursor is empty or unchanged", "Eliminates infinite pagination loops against bad responses.")
                        ])
                ]),

            // =========================================================================
            // GROUP 4: PLATFORMS & REFERENCE
            // =========================================================================
            new("platforms", "Platforms & NativeAOT", "Platforms",
                "Deploy Klyroo.Hotkey in ASP.NET Core Minimal APIs, Blazor Server BFFs, background workers, and NativeAOT containers.",
                [
                    new("targets", "Deployment Architecture",
                        TableHeaders: ["Host Type", "Pattern", "Notes"],
                        TableRows:
                        [
                            new("ASP.NET Core / Blazor Server", "Direct AddKlyrooHotkey() in server DI", "Always authorize user ownership of browser.Id on every endpoint."),
                            new("Blazor WASM / .NET MAUI", "Call your own BFF endpoint; never embed API keys", "BFF calls HotkeyClient and returns short-lived ask.Link or embed.Url."),
                            new("NativeAOT API / Worker", "dotnet publish -c Release -p:PublishAot=true", "Zero reflection; uses HotkeyJsonContext source-generated JSON.")
                        ])
                ]),

            new("api", "API Reference", "Reference",
                "Complete public API reference for Klyroo.Hotkey (contracts, client, webhook verifier, exceptions, and DI extensions).",
                [],
                ApiTypes:
                [
                    typeof(HotkeyClient),
                    typeof(HotkeyWebhook),
                    typeof(HotkeyException),
                    typeof(HotkeyServiceCollectionExtensions),
                    typeof(HotkeyBrowser),
                    typeof(HotkeyAsk),
                    typeof(HotkeyEmbed),
                    typeof(HotkeyEvent),
                    typeof(BrowserCreate),
                    typeof(AskCreate),
                    typeof(EmbedCreate)
                ])
        ]);
}
