using Klyroo.Guides;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class Catalog
{
    /// <summary>Components of the Klyroo.Guides package: the Package of their bundle entry is Klyroo.Guides.</summary>
    private static readonly ComponentDoc[] GuidesLib =
    [
        new("guide-provider", "GuideProvider", "Guides", "Draws the step of the guide that runs: the page is dark except for the target, and a card explains it. Mount one in the layout, and start a guide with GuideService.",
            [new("A tour", typeof(Examples.GuideTourExample), "GuideService.StartAsync takes a guide of the catalog by its name, or a guide you build in the component as here. A step names its element with data-guide, on an HTML element or on a component."),
             new("Learning by doing", typeof(Examples.GuideActionExample), "Advance says what moves the guide on: the Next button, a click on the target (TargetClick) or a call to CompleteStepAsync from your code (App). The user can use the target of the last two while the step is shown."),
             new("A question", typeof(Examples.GuideBranchExample), "Choices replaces the Next button with one button per answer, and each leads to a step. NextStepId of a step does the same for Next. Back returns to the step the user really saw, and the counter follows their path."),
             new("Inside a dialog", typeof(Examples.GuideDialogExample), "OnBeforeShowAsync opens the dialog before its step shows, and the card goes above it. Escape closes the guide and leaves the dialog open.")],
            [typeof(KlyGuideProvider)]),
        new("guide-checklist", "GuideChecklist", "Guides", "A getting started card: the guides of the app with what is done, a progress bar and a button to start, continue or see each one again.",
            [new("Two guides", typeof(Examples.GuideChecklistExample), "The list shows the guides added in AddKlyrooGuides, or the ones GuideIds names. The progress is kept in the browser, so it is still there after a reload.")],
            [typeof(KlyGuideChecklist)]),
        new("guide-beacons", "GuideBeacons", "Guides", "A dot on what is new, that opens a text or starts a guide. Mount one in the layout.",
            [new("Two beacons", typeof(Examples.GuideBeaconExample), "AddBeacon registers a dot with the data-guide name of its target. Got it dismisses it for good, in the store of the progress; Escape only closes the card.")],
            [typeof(KlyGuideBeacons)]),
    ];
}
