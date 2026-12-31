using Klyroo.Dashboard;
using Klyroo.DB;

namespace KlyrooAdminApp.Services;

/// <summary>
/// Numbers computed from the customers and the orders, that follow every change of them: a page registers <see cref="Source"/> with its dashboard and reads
/// <see cref="Value"/>. They are computed once per change, not once per block.
/// </summary>
public sealed class LiveReport<T> : IDisposable where T : class
{
    private readonly LiveView<Customer> _customers;
    private readonly LiveView<Order> _orders;
    private readonly Func<IReadOnlyList<Customer>, IReadOnlyList<Order>, T> _compute;
    private Action? _changed;
    private T? _value;

    public LiveReport(BackOfficeDb db, string key, Func<IReadOnlyList<Customer>, IReadOnlyList<Order>, T> compute)
    {
        _compute = compute;
        _customers = db.Customers.Observe();
        _orders = db.Orders.Observe();
        _customers.Changed += OnCustomers;
        _orders.Changed += OnOrders;
        Source = DashboardLiveSource.Create(
            key,
            value: () => Value,
            subscribe: changed =>
            {
                _changed += changed;
                return () => _changed -= changed;
            },
            state: () => (_customers.Status, _orders.Status) switch
            {
                (LiveStatus.Error, _) or (_, LiveStatus.Error) => DashboardResourceState.Error,
                (LiveStatus.Ready, LiveStatus.Ready) => DashboardResourceState.Ready,
                _ => DashboardResourceState.Loading,
            },
            error: () => (_customers.Error ?? _orders.Error)?.Message,
            refresh: ct => Task.WhenAll(db.Customers.RefreshAsync(ct), db.Orders.RefreshAsync(ct)));
    }

    public DashboardLiveSource<T> Source { get; }

    public T Value => _value ??= _compute(_customers.Rows, _orders.Rows);

    /// <summary>Computes again, when something else than a row changed: a filter, a period.</summary>
    public void Invalidate()
    {
        _value = null;
        _changed?.Invoke();
    }

    public void Dispose()
    {
        _customers.Changed -= OnCustomers;
        _orders.Changed -= OnOrders;
        _customers.Dispose();
        _orders.Dispose();
    }

    private void OnCustomers(object? sender, LiveViewChangedEventArgs<Customer> e) => Invalidate();

    private void OnOrders(object? sender, LiveViewChangedEventArgs<Order> e) => Invalidate();
}
