using System.Globalization;

namespace KlyrooAdminApp.Services;

/// <summary>A customer of the company, as the back office sees it.</summary>
/// <param name="Version">Counts the changes the API accepted. An edit says which one it was made on, so that two people cannot overwrite each other.</param>
public sealed record Customer(
    Guid Id, string Name, string Region, string Tier, decimal Arr, int Health, DateOnly Since, string Contact, string Notes = "", int Version = 1);

/// <summary>An order of a customer.</summary>
public sealed record Order(Guid Id, int Number, Guid CustomerId, DateOnly Day, decimal Amount, string Channel, string Status);

/// <summary>An order with what the list shows of its customer.</summary>
public sealed record OrderLine(Guid Id, int Number, Guid CustomerId, string Customer, string Region, DateOnly Day, decimal Amount, string Channel, string Status);

/// <summary>The values that a choice of the app offers.</summary>
public static class Choices
{
    public static readonly string[] Regions = ["EMEA", "Americas", "APAC"];
    public static readonly string[] Tiers = ["Standard", "Plus", "Enterprise"];
    public static readonly string[] Channels = ["Web", "Partner", "Phone"];
    public static readonly string[] Statuses = ["New", "Paid", "Shipped", "Refunded"];

    /// <summary>A customer below this health score is at risk.</summary>
    public const int AtRisk = 50;

    /// <summary>The first day of the week of a date, a Monday.</summary>
    public static DateOnly WeekOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>A day as the pages write it.</summary>
    public static string Text(DateOnly day) => day.ToString("MMM d, yyyy", CultureInfo.CurrentCulture);
}
