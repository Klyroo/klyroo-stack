using System.Globalization;
using Klyroo.DB;

namespace KlyrooAdminApp.Services;

/// <summary>
/// The database of the app, in the browser. The pages query it with LINQ and write to it at once; each write then goes to the API in the background, waits
/// while there is no network, and is undone when the API refuses it.
/// </summary>
public sealed class BackOfficeDb : LiveDb
{
    public BackOfficeDb(LiveDbOptions options, SampleApi api) : base(options)
    {
        Customers = AddCollection(new QueryCollectionOptions<Customer, Guid>
        {
            Name = "customers",
            Key = c => c.Id,
            Fetch = api.GetCustomersAsync,
            VersionTag = c => c.Version.ToString(CultureInfo.InvariantCulture),
            OnInsert = SaveAsync,
            OnUpdate = SaveAsync,
            OnDelete = async (m, ct) =>
            {
                await api.DeleteCustomersAsync([.. m.Keys], ct);
                m.Confirm();
            },
            OnConflict = Merge,
            PersistWith = AppJson.Default.Customer,
        });
        Orders = AddCollection(new QueryCollectionOptions<Order, Guid>
        {
            Name = "orders",
            Key = o => o.Id,
            Fetch = api.GetOrdersAsync,
            OnUpdate = async (m, ct) =>
            {
                await api.PutOrdersAsync([.. m.Rows], ct);
                m.Confirm();
            },
            PersistWith = AppJson.Default.Order,
        });

        // The API answers with the rows as it saved them, with their new version: confirming them saves the request that would load them again.
        async Task SaveAsync(MutationContext<Customer, Guid> m, CancellationToken ct) =>
            m.Confirm(await api.PutCustomersAsync([.. m.Mutations.Select(x => (x.Modified!, x.VersionTag))], ct));
    }

    public LiveCollection<Customer, Guid> Customers { get; }

    public LiveCollection<Order, Guid> Orders { get; }

    /// <summary>Every order with the name of its customer, the newest first. The orders of a deleted customer are left out.</summary>
    public LiveQuery<OrderLine> OrderLines =>
        from o in Orders
        join c in Customers on o.CustomerId equals c.Id
        orderby o.Number descending
        select new OrderLine(o.Id, o.Number, c.Id, c.Name, c.Region, o.Day, o.Amount, o.Channel, o.Status);

    /// <summary>
    /// Two people changed the same customer. Changes of different fields are put together; when both changed the same one, the write waits and the page of the
    /// customer asks which to keep.
    /// </summary>
    private static Task<ConflictResolution<Customer>> Merge(LiveConflict<Customer, Guid> conflict, CancellationToken cancellationToken)
    {
        if (conflict is not { Kind: MutationKind.Update, Base: { } before, Local: { } mine, Server: { } theirs })
            return Task.FromResult(conflict.DeferToUser());
        if (Both(c => c.Name) || Both(c => c.Contact) || Both(c => c.Region) || Both(c => c.Tier) || Both(c => c.Arr) || Both(c => c.Notes))
            return Task.FromResult(conflict.DeferToUser());

        return Task.FromResult(conflict.Merge(theirs with
        {
            Name = Pick(c => c.Name),
            Contact = Pick(c => c.Contact),
            Region = Pick(c => c.Region),
            Tier = Pick(c => c.Tier),
            Arr = Pick(c => c.Arr),
            Notes = Pick(c => c.Notes),
        }));

        T Pick<T>(Func<Customer, T> field) => Equals(field(mine), field(before)) ? field(theirs) : field(mine);
        bool Both<T>(Func<Customer, T> field) =>
            !Equals(field(mine), field(before)) && !Equals(field(theirs), field(before)) && !Equals(field(mine), field(theirs));
    }
}
