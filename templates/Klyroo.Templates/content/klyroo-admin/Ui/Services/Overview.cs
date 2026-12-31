namespace KlyrooAdminApp.Services;

public sealed record WeekRevenue(DateOnly Week, decimal Revenue, int Orders);

public sealed record RegionRevenue(string Region, decimal Revenue, int Orders);

public sealed record CustomerRevenue(Guid Id, string Name, string Region, double Revenue, double Health);

/// <summary>A period, both days included, and the one of the same length just before it.</summary>
public sealed record Period(DateOnly From, DateOnly To)
{
    public int Days => To.DayNumber - From.DayNumber + 1;

    public Period Before => new(From.AddDays(-Days), From.AddDays(-1));

    public bool Contains(DateOnly day) => day >= From && day <= To;

    public override string ToString() => $"{Choices.Text(From)} to {Choices.Text(To)}";
}

/// <summary>Every number of the dashboard, computed together from the customers and the orders.</summary>
public sealed record Overview(
    Period Period, IReadOnlyList<WeekRevenue> Weeks, double Revenue, double PreviousRevenue, int Orders, int PreviousOrders,
    int Customers, int AtRisk, double AverageHealth,
    IReadOnlyList<RegionRevenue> Regions, IReadOnlyList<CustomerRevenue> Top, IReadOnlyList<OrderLine> Recent)
{
    /// <param name="region">The region to keep, or null for all of them.</param>
    /// <param name="period">The period to count, or null for the last thirty days. The weeks of the chart are always all of them.</param>
    public static Overview Of(IReadOnlyList<Customer> customers, IReadOnlyList<Order> orders, string? region, Period? period)
    {
        var kept = customers.Where(c => region is null || c.Region == region).ToDictionary(c => c.Id);
        // A refunded order brought nothing, and the order of a deleted customer has nobody to show.
        var paid = orders.Where(o => o.Status != "Refunded" && kept.ContainsKey(o.CustomerId)).ToList();
        var last = orders.Count == 0 ? DateOnly.FromDateTime(DateTime.UtcNow) : orders.Max(o => o.Day);
        period ??= new Period(last.AddDays(-29), last);

        var now = paid.Where(o => period.Contains(o.Day)).ToList();
        var before = paid.Where(o => period.Before.Contains(o.Day)).ToList();
        return new Overview(
            period,
            [.. paid.GroupBy(o => Choices.WeekOf(o.Day)).OrderBy(g => g.Key).Select(g => new WeekRevenue(g.Key, g.Sum(o => o.Amount), g.Count()))],
            (double)now.Sum(o => o.Amount), (double)before.Sum(o => o.Amount), now.Count, before.Count,
            kept.Count, kept.Values.Count(c => c.Health < Choices.AtRisk), kept.Count == 0 ? 0 : kept.Values.Average(c => c.Health),
            [.. now.GroupBy(o => kept[o.CustomerId].Region).Select(g => new RegionRevenue(g.Key, g.Sum(o => o.Amount), g.Count())).OrderByDescending(r => r.Revenue)],
            [.. now.GroupBy(o => o.CustomerId).Select(g => (Customer: kept[g.Key], Revenue: g.Sum(o => o.Amount))).OrderByDescending(x => x.Revenue).Take(6)
                .Select(x => new CustomerRevenue(x.Customer.Id, x.Customer.Name, x.Customer.Region, (double)x.Revenue, x.Customer.Health))],
            [.. now.OrderByDescending(o => o.Number).Take(6)
                .Select(o => new OrderLine(o.Id, o.Number, o.CustomerId, kept[o.CustomerId].Name, kept[o.CustomerId].Region, o.Day, o.Amount, o.Channel, o.Status))]);
    }
}
