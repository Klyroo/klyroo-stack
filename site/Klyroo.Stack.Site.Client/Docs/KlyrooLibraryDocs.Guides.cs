using Klyroo.Guides;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class KlyrooLibraryDocs
{
    private static LibraryDocTree BuildGuides() => new(
        "guides", "Klyroo.Guides", "#84cc16",
        [
            new("", "Introduction & How It Works", "Getting Started",
                "Product tours and getting started checklists for Blazor. A guide is a list of steps written in C#; each step names an element of the page, and the user is taken from one to the next.",
                [
                    new("overview", "What is Klyroo.Guides?",
                        Paragraphs:
                        [
                            "People learn an app faster on its real screens than in a help page. Klyroo.Guides darkens the page except for one element, puts a card beside it, and goes on when the user presses Next, clicks the element, or finishes the work the step asks for.",
                            "GuideService holds the state and has no UI dependency, so a guide can be tested without a browser. KlyGuideProvider draws the current step, and KlyGuideChecklist lists the guides with what is done."
                        ]),
                    new("packages", "Two Packages",
                        TableHeaders: ["Package", "What It Has", "Use It When"],
                        TableRows:
                        [
                            new("Klyroo.Guides.Core", "Guide, GuideStep, GuideService, IGuideProgressStore", "You test guides, or store their progress in a project without a UI."),
                            new("Klyroo.Guides", "KlyGuideProvider, KlyGuideChecklist, AddKlyrooGuides()", "A Blazor Web App or a .NET MAUI Blazor Hybrid app.")
                        ])
                ]),

            new("installation", "Installation & Setup", "Getting Started",
                "Add the package, register your guides, link the stylesheet and mount one provider in the layout.",
                [
                    new("install", "1. Install the Package",
                        CodeSamples: [new("Terminal", "dotnet add package Klyroo.Guides --prerelease")]),
                    new("di", "2. Register the Guides",
                        CodeSamples:
                        [
                            new("Program.cs", """
                                using Klyroo.Guides;

                                builder.Services.AddKlyrooGuides(g => g.Add(new Guide("first-invoice")
                                {
                                    Title = "Send your first invoice",
                                    AutoStart = true,
                                    Steps =
                                    [
                                        new("welcome") { Title = "Two steps, one minute", Route = "invoices" },
                                        new("create") { Title = "Create it here", Target = "new-invoice" },
                                    ],
                                }));
                                """)
                        ],
                        Callout: "AddKlyrooStack() registers Klyroo.Guides too. Call AddKlyrooGuides(g => ...) after it to add your guides. In a WebAssembly or Auto app, register the same guides in the server project and in the .Client project."),
                    new("mount", "3. Mount the Provider and Name the Targets",
                        CodeSamples:
                        [
                            new("App.razor, in <head>", """
                                <link rel="stylesheet" href="@Assets["_content/Klyroo.Guides/klyroo-guides.css"]" />
                                """),
                            new("MainLayout.razor", "<KlyGuideProvider />"),
                            new("Invoices.razor", "<KlyButton Label=\"New invoice\" data-guide=\"new-invoice\" />")
                        ],
                        Callout: "The provider needs an interactive render mode. On a page rendered statically it shows nothing. An app that already links klyroo-stack.css does not need klyroo-guides.css.")
                ]),

            new("steps", "Steps & Targets", "Core API",
                "What a step can say, what moves the guide on, and what happens when the page is not as expected.",
                [
                    new("advance", "What Moves a Guide On",
                        TableHeaders: ["Advance", "The Guide Goes On When", "Example"],
                        TableRows:
                        [
                            new("GuideAdvance.Button", "The user presses Next (the default).", "Explaining what a chart shows."),
                            new("GuideAdvance.TargetClick", "The user clicks the target.", "Opening a menu."),
                            new("GuideAdvance.App", "Your code calls CompleteStepAsync.", "Saving a form.")
                        ],
                        CodeSamples:
                        [
                            new("Customers.razor", """
                                private async Task SaveAsync()
                                {
                                    await Customers.AddAsync(_customer);
                                    // Does nothing unless this step is the current one.
                                    await Guides.CompleteStepAsync("first-customer", "save");
                                }
                                """)
                        ]),
                    new("pages", "Guides Across Pages",
                        Paragraphs: ["A step with a Route goes to that page first, then waits for its target. Back returns to the page before. When the user leaves by another way the guide pauses, and continues when they come back."],
                        CodeSamples:
                        [
                            new("Program.cs", """
                                Steps =
                                [
                                    new("list") { Title = "Your customers", Target = "customer-list", Route = "customers" },
                                    new("billing") { Title = "Then set how they pay", Target = "billing-form", Route = "settings/billing" },
                                ]
                                """)
                        ]),
                    new("missing", "Conditions and Missing Targets",
                        Bullets:
                        [
                            "SkipWhen leaves out a step this user should not see, and the counter follows.",
                            "AvailableWhen leaves out a whole guide, in the checklist too.",
                            "A target that does not come within TargetTimeout (5 seconds by default) is skipped, reported by GuideService.Occurred and written to the log in Development."
                        ])
                ]),

            new("checklist", "Checklist & Progress", "Core API",
                "List the guides on a home page, and keep the progress in the browser or with the account of the user.",
                [
                    new("list", "Getting Started Checklist",
                        CodeSamples:
                        [
                            new("Home.razor", """
                                <KlyGuideChecklist Title="Set up your workspace"
                                                   GuideIds="@(["first-customer", "first-invoice"])"
                                                   HideWhenCompleted />
                                """)
                        ]),
                    new("store", "Keep the Progress in Your Database",
                        Paragraphs: ["The progress is in the local storage of the browser by default. Register your own scoped IGuideProgressStore to keep it with the account, so a guide completed on one device does not come back on another."],
                        CodeSamples:
                        [
                            new("Program.cs", "builder.Services.AddScoped<IGuideProgressStore, DatabaseGuideProgressStore>();")
                        ]),
                    new("events", "Analytics",
                        CodeSamples:
                        [
                            new("Analytics.cs", """
                                guides.Occurred += happened =>
                                    analytics.Track($"guide_{happened.Kind}", happened.Guide.Id, happened.Step?.Id);
                                """)
                        ])
                ]),

            MauiAndAotPage("Klyroo.Guides", "Klyroo.Guides.Core", "Klyroo.Guides", "builder.Services.AddKlyrooGuides(g => g.Add(AppGuides.FirstInvoice));", """
                // The engine has no UI dependency: your own view can draw the current step.
                var guides = new GuideService(catalog, new InMemoryGuideProgressStore());
                guides.Changed += () => ShowStep(guides.Step);
                await guides.StartAsync("first-invoice");
                """),

            new("api", "API Reference", "Reference",
                "The public types of Klyroo.Guides and Klyroo.Guides.Core.",
                [],
                ApiTypes:
                [
                    typeof(KlyGuideProvider),
                    typeof(KlyGuideChecklist),
                    typeof(KlyrooGuidesOptions),
                    typeof(Guide),
                    typeof(GuideStep),
                    typeof(GuideService),
                    typeof(GuideEvent),
                    typeof(GuideProgress),
                    typeof(IGuideProgressStore)
                ])
        ]);
}
