using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Klyroo.DB;

namespace KlyrooAdminApp.Services;

/// <summary>A request the sample API received, for the page that shows them.</summary>
public sealed record ApiCall(DateTimeOffset At, string Request, string Answer, bool Failed);

/// <summary>
/// The API of the app, simulated on the device so that the template runs with no server. It behaves like one: it takes time, it can be out of reach, it can
/// refuse a write, and it answers 409 when somebody else changed a row first. Its rows are in a storage of their own, next to the ones of
/// <see cref="BackOfficeDb"/>, so a change is still there after a reload. Delete this class and call your HTTP API from <see cref="BackOfficeDb"/>.
/// </summary>
public sealed class SampleApi(ILiveStorage storage) : IAsyncDisposable
{
    private const int LogLength = 12;
    private const string Customers = "customers", Orders = "orders", Setup = "setup";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<ApiCall> _log = [];
    private bool _seeded;
    private bool _online = true;

    /// <summary>Whether the network is there.</summary>
    public bool Online
    {
        get => _online;
        set
        {
            _online = value;
            Changed?.Invoke();
        }
    }

    /// <summary>Whether every write is refused, as a server does with a value it does not accept.</summary>
    public bool RefusesWrites { get; set; }

    /// <summary>How long an answer takes, in milliseconds.</summary>
    public int Latency { get; set; } = 150;

    /// <summary>The last requests, the most recent first.</summary>
    public IReadOnlyList<ApiCall> Log => _log;

    /// <summary>Raised when <see cref="Log"/> or <see cref="Online"/> changes.</summary>
    public event Action? Changed;

    public Task<IEnumerable<Customer>?> GetCustomersAsync(CancellationToken ct) =>
        AnswerAsync("GET /customers", () => ReadAsync(Customers, AppJson.Default.Customer, ct), ct);

    public Task<IEnumerable<Order>?> GetOrdersAsync(CancellationToken ct) =>
        AnswerAsync("GET /orders", () => ReadAsync(Orders, AppJson.Default.Order, ct), ct);

    /// <summary>Saves customers, all or none, and returns them with their new version. 409 when one is no longer at the version the change was made on.</summary>
    public Task<IReadOnlyList<Customer>> PutCustomersAsync(IReadOnlyList<(Customer Row, string? Version)> changes, CancellationToken ct) =>
        AnswerAsync($"PUT /customers ({changes.Count})", async () =>
        {
            RefuseIfAsked();
            var current = (await ReadAsync(Customers, AppJson.Default.Customer, ct))!.ToDictionary(c => c.Id);
            var saved = new List<Customer>();
            foreach (var (row, version) in changes)
            {
                var exists = current.TryGetValue(row.Id, out var stored);
                // A new row that is already there is the same request sent twice: the answer to the first one was lost.
                if (version is not null && (!exists || stored!.Version.ToString(System.Globalization.CultureInfo.InvariantCulture) != version))
                    throw new HttpRequestException("Somebody else changed this customer.", null, HttpStatusCode.Conflict);
                saved.Add(row with { Version = (stored?.Version ?? 0) + 1 });
            }
            await WriteAsync(Customers, saved, c => c.Id, AppJson.Default.Customer, ct);
            return (IReadOnlyList<Customer>)saved;
        }, ct);

    public Task DeleteCustomersAsync(IReadOnlyList<Guid> ids, CancellationToken ct) =>
        AnswerAsync($"DELETE /customers ({ids.Count})", async () =>
        {
            RefuseIfAsked();
            await storage.SaveRowsAsync(Customers, [], [.. ids.Select(id => id.ToString())], ct);
            return true;
        }, ct);

    public Task PutOrdersAsync(IReadOnlyList<Order> orders, CancellationToken ct) =>
        AnswerAsync($"PUT /orders ({orders.Count})", async () =>
        {
            RefuseIfAsked();
            await WriteAsync(Orders, orders, o => o.Id, AppJson.Default.Order, ct);
            return true;
        }, ct);

    /// <summary>Changes a customer as another user of the app would, behind the back of this one.</summary>
    public async Task ChangeAsColleagueAsync(Guid id, Func<Customer, Customer> change, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if ((await ReadAsync(Customers, AppJson.Default.Customer, ct))!.FirstOrDefault(c => c.Id == id) is not { } row) return;
            await WriteAsync(Customers, [change(row) with { Version = row.Version + 1 }], c => c.Id, AppJson.Default.Customer, ct);
            Write($"PUT /customers ({row.Name}), by a colleague", "200 OK", failed: false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Puts the sample data back as it was on the first visit.</summary>
    public async Task ResetAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            await storage.ClearAsync(ct);
            _seeded = false;
            await SeedAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public ValueTask DisposeAsync() => storage.DisposeAsync();

    private async Task<T> AnswerAsync<T>(string request, Func<Task<T>> answer, CancellationToken ct)
    {
        if (Online) await Task.Delay(Latency, ct);
        if (!Online)
        {
            Write(request, "No network", failed: true);
            // No status code: LiveDb knows the request never arrived, keeps the write and sends it again.
            throw new HttpRequestException("The network is off.");
        }
        await _gate.WaitAsync(ct);
        try
        {
            await SeedAsync(ct);
            var result = await answer();
            Write(request, "200 OK", failed: false);
            return result;
        }
        catch (HttpRequestException error) when (error.StatusCode is { } status)
        {
            Write(request, $"{(int)status} {(status == HttpStatusCode.Conflict ? "Conflict" : "Refused")}", failed: true);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private void RefuseIfAsked()
    {
        if (RefusesWrites) throw new HttpRequestException("The API refused this change.", null, HttpStatusCode.UnprocessableEntity);
    }

    private async Task SeedAsync(CancellationToken ct)
    {
        if (_seeded) return;
        if ((await storage.LoadRowsAsync(Setup, ct)).Count == 0)
        {
            var (customers, orders) = SampleData.Create(DateOnly.FromDateTime(DateTime.UtcNow));
            await WriteAsync(Customers, customers, c => c.Id, AppJson.Default.Customer, ct);
            await WriteAsync(Orders, orders, o => o.Id, AppJson.Default.Order, ct);
            await storage.SaveRowsAsync(Setup, [new StoredRow("seeded", "true")], [], ct);
        }
        _seeded = true;
    }

    private async Task<IEnumerable<T>?> ReadAsync<T>(string table, JsonTypeInfo<T> json, CancellationToken ct) =>
        [.. (await storage.LoadRowsAsync(table, ct)).Select(row => JsonSerializer.Deserialize(row.Json, json)!)];

    private ValueTask WriteAsync<T>(string table, IEnumerable<T> rows, Func<T, Guid> key, JsonTypeInfo<T> json, CancellationToken ct) =>
        storage.SaveRowsAsync(table, [.. rows.Select(row => new StoredRow(key(row).ToString(), JsonSerializer.Serialize(row, json)))], [], ct);

    private void Write(string request, string answer, bool failed)
    {
        _log.Insert(0, new ApiCall(DateTimeOffset.Now, request, answer, failed));
        if (_log.Count > LogLength) _log.RemoveAt(LogLength);
        Changed?.Invoke();
    }
}
