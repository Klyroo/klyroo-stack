using Klyroo.Query;

namespace KlyrooAdminApp.Services;

/// <summary>What the orders list may ask for.</summary>
public static class OrderSchema
{
    public static readonly DataListSchema<OrderLine> Schema = DataListSchema.For<OrderLine>(s => s
        .RowKey(o => o.Id)
        .RowLabel(o => $"Order {o.Number}")
        .Search(o => o.Customer)
        .Field(o => o.Number, f => f.Key("number").Sortable())
        .Field(o => o.Customer, f => f.Key("customer").Sortable())
        .Field(o => o.Status, f => f.Key("status").Sortable().Filter(DataListFilter.Option().WithFacets()))
        .Field(o => o.Channel, f => f.Key("channel").Sortable().Filter(DataListFilter.Option().WithFacets()))
        .Field(o => o.Region, f => f.Key("region").Sortable().Filter(DataListFilter.Option().WithFacets()))
        .Field(o => o.Day, f => f.Key("day").Sortable().Filter(DataListFilter.Date()))
        .Field(o => o.Amount, f => f.Key("amount").Sortable().Filter(DataListFilter.Number(min: 0)))
        .DefaultSort(o => o.Number, descending: true)
        .DefaultPageSize(25));
}
