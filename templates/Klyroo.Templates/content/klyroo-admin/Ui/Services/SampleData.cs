namespace KlyrooAdminApp.Services;

/// <summary>The rows the sample API starts with: always the same ones, dated from the day they are made.</summary>
public static class SampleData
{
    private const int Weeks = 26;

    private static readonly string[] _names =
    [
        "Acme Corp", "Nordic Retail", "Pacific Labs", "Blue Harbor", "Orbit Analytics", "Fernwood Studio", "Kite Logistics", "Granite Bank",
        "Lumen Health", "Maple Foods", "Quanta Cloud", "Redwood Energy", "Summit Travel", "Tidal Media", "Umbra Security", "Vertex Legal",
        "Willow Schools", "Zenith Motors", "Atlas Freight", "Beacon Labs", "Cobalt Retail", "Delta Printing", "Ember Coffee", "Flint Tools",
    ];

    private static readonly string[] _contacts = ["ada", "grace", "linus", "margaret", "alan", "edsger"];

    /// <summary>The id of a sample customer, from 1: an address such as <c>customers/00000000-0000-0000-0000-000000000001</c> stays valid.</summary>
    public static Guid CustomerId(int number) => new($"00000000-0000-0000-0000-{number:D12}");

    public static (IReadOnlyList<Customer> Customers, IReadOnlyList<Order> Orders) Create(DateOnly today)
    {
        decimal[] tierArr = [12_000m, 48_000m, 140_000m];
        var customers = _names.Select((name, i) => new Customer(
            CustomerId(i + 1), name, Choices.Regions[(i + i / 3) % 3], Choices.Tiers[i % 3], tierArr[i % 3] + (i * 1_370 % 9_000),
            30 + (i * 37) % 70, today.AddDays(-(Weeks * 7 + i * 15 + 4)), $"{_contacts[i % _contacts.Length]}@{name.ToLowerInvariant().Replace(" ", "")}.example")).ToList();

        // A generator of its own, not Random: the same rows on every version of .NET.
        var state = 20_261u;
        int Next(int max)
        {
            state = state * 1_664_525u + 1_013_904_223u;
            return (int)((state >> 8) % (uint)max);
        }

        var days = new List<DateOnly>();
        var monday = Choices.WeekOf(today);
        for (var week = Weeks - 1; week >= 0; week--)
        {
            // The business grows a little every week, and slows down one week out of six.
            var count = 9 + (Weeks - week) / 3 + Next(5) - (week % 6 == 0 ? 4 : 0);
            for (var i = 0; i < count; i++)
            {
                // More orders on Tuesday and Wednesday than at the end of the week.
                var day = monday.AddDays(-7 * week + Math.Min(Next(7), Next(7)));
                days.Add(day > today ? today : day);
            }
        }
        // The numbers follow the dates.
        days.Sort();

        var orders = new List<Order>();
        foreach (var day in days)
        {
            var customer = customers[Next(customers.Count)];
            var tier = Array.IndexOf(Choices.Tiers, customer.Tier) + 1;
            var amount = Math.Round((120m + Next(900)) * tier * (Next(12) == 0 ? 3.2m : 1m), 2);
            var age = today.DayNumber - day.DayNumber;
            var status = Next(25) == 0 ? "Refunded" : age > 10 ? "Shipped" : age > 3 ? "Paid" : "New";
            orders.Add(new Order(new Guid($"00000000-0000-0000-0001-{orders.Count + 1:D12}"), 1_001 + orders.Count, customer.Id, day, amount, Choices.Channels[Math.Min(Next(3), Next(3))], status));
        }
        return (customers, orders);
    }
}
