using Klyroo.Guides;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class Catalog
{
    /// <summary>Components of the Klyroo.Guides package: the Package of their bundle entry is Klyroo.Guides.</summary>
    private static readonly ComponentDoc[] GuidesLib =
    [
        new("guide-provider", "GuideProvider", "Guides", "Draws the step of the guide that runs: the page is dark except for the target, and a card explains it. Mount one in the layout, and start a guide with GuideService.",
            [new("A tour", typeof(Examples.GuideTourExample), "GuideService.StartAsync takes a guide of the catalog by its name, or a guide you build in the component as here. A step names its element with data-guide, on an HTML element or on a component."),
             new("Learning by doing", typeof(Examples.GuideActionExample), "Advance says what moves the guide on: the Next button, a click on the target (TargetClick) or a call to CompleteStepAsync from your code (App). The user can use the target of the last two while the step is shown.")],
            [typeof(KlyGuideProvider)]),
        new("guide-checklist", "GuideChecklist", "Guides", "A getting started card: the guides of the app with what is done, a progress bar and a button to start, continue or see each one again.",
            [new("Two guides", typeof(Examples.GuideChecklistExample), "The list shows the guides added in AddKlyrooGuides, or the ones GuideIds names. The progress is kept in the browser, so it is still there after a reload.")],
            [typeof(KlyGuideChecklist)]),
    ];
}
