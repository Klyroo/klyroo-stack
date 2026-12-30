namespace Klyroo.Playground.Data;

/// <summary>The rows of the Charts playground: sample data, the same at every visit.</summary>
public static class ChartSamples
{
    public sealed record Sale(string Month, string Region, decimal Revenue);

    public sealed record DayVisits(DateOnly Day, int Count);

    public sealed record Request(double Milliseconds);

    public sealed record HourOrders(string Day, string Hour, int Count);

    public sealed record Browser(string Name, int Visits);

    public static readonly IReadOnlyList<Sale> Sales =
    [
        new("Jan", "Europe", 21_300), new("Jan", "Asia", 8_300), new("Jan", "Americas", 12_100),
        new("Feb", "Europe", 24_100), new("Feb", "Asia", 11_600), new("Feb", "Americas", 11_400),
        new("Mar", "Europe", 26_800), new("Mar", "Asia", 14_900), new("Mar", "Americas", 13_700),
        new("Apr", "Europe", 25_900), new("Apr", "Asia", 18_200), new("Apr", "Americas", 15_300),
        new("May", "Europe", 28_400), new("May", "Asia", 19_700), new("May", "Americas", 14_800),
    ];

    /// <summary>Ninety days that grow, with quiet weekends and one very busy day, so that a mean and a log scale have something to show.</summary>
    public static readonly IReadOnlyList<DayVisits> Visits =
    [
        .. Enumerable.Range(0, 90).Select(i =>
        {
            var day = new DateOnly(2026, 9, 1).AddDays(i);
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0.6 : 1;
            var noise = 1 + 0.18 * Math.Sin(i * 1.7) * Math.Cos(i * 0.9);
            return new DayVisits(day, (int)((400 + 9 * i) * weekend * noise * (i == 52 ? 4 : 1)));
        }),
    ];

    /// <summary>Response times with a long tail.</summary>
    public static readonly IReadOnlyList<Request> Requests =
        [.. Enumerable.Range(1, 400).Select(i => new Request(Math.Round(40 + 55 * -Math.Log(1 - (i - 0.5) / 400) + 12 * Math.Sin(i), 1)))];

    public static readonly IReadOnlyList<HourOrders> Orders =
    [
        .. new (string Day, int[] Counts)[]
        {
            ("Mon", [12, 31, 46, 38, 27, 9]),
            ("Tue", [15, 34, 52, 41, 30, 14]),
            ("Wed", [11, 29, 49, 44, 33, 12]),
            ("Thu", [18, 37, 58, 47, 39, 21]),
            ("Fri", [21, 42, 63, 51, 28, 7]),
        }.SelectMany(d => d.Counts.Select((count, i) => new HourOrders(d.Day, $"{8 + 2 * i:00}:00", count))),
    ];

    public static readonly IReadOnlyList<Browser> Browsers = [new("Chrome", 6_240), new("Safari", 2_910), new("Edge", 1_480), new("Firefox", 1_130), new("Other", 640)];
}
