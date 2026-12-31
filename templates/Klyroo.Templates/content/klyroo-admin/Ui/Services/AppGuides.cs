using Klyroo.Guides;

namespace KlyrooAdminApp.Services;

/// <summary>The tours of the app. A step points at an element that carries its name in <c>data-guide</c>, and opens the page it is on.</summary>
public static class AppGuides
{
    public static readonly Guide Tour = new("tour")
    {
        Title = "Look around",
        Description = "The dashboard, the customers and where the data lives.",
        Steps =
        [
            new("revenue") { Title = "Drag over the chart", Text = "Select a few weeks: every number of the page follows the period.", Target = "revenue", Route = "./", Placement = GuidePlacement.Top },
            new("search") { Title = "Go anywhere", Text = "Press Ctrl K, or Cmd K on a Mac, to find a page or a customer.", Target = "search" },
            new("customers") { Title = "Edit in place", Text = "Click a name or a revenue to change it. The other pages have the new value at once.", Target = "customers", Route = "customers", Placement = GuidePlacement.Top },
            new("sync") { Title = "Always know what is saved", Text = "This says when a change is still waiting for the server. It opens the page that shows the data of the app.", Target = "sync" },
        ],
    };

    public static readonly Guide Offline = new("offline")
    {
        Title = "Work without a network",
        Description = "Turn the network off, change a customer, and come back online.",
        Steps =
        [
            new("network") { Title = "Turn the network off", Text = "Use this switch, then press Next.", Target = "network", Route = "data", Interactive = true },
            new("change") { Title = "Change something", Text = "Edit a customer here. The change is kept in the app and waits.", Target = "customers", Route = "customers", Interactive = true, Placement = GuidePlacement.Top },
            new("back") { Title = "Turn it on again", Text = "The waiting changes leave in the order they were made.", Target = "network", Route = "data", Interactive = true },
        ],
    };

    public static readonly IReadOnlyList<Guide> All = [Tour, Offline];
}
