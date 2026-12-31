using System.Globalization;
using Bunit;
using Klyroo.Agent;
using Klyroo.Dashboard;
using Klyroo.DB;
using Klyroo.Display;
using Klyroo.Form;
using Klyroo.Guides;
using Klyroo.Query;
using Klyroo.Spreadsheet;
using Klyroo.Stack;
using Klyroo.Table;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Stack.Tests;

public sealed class StackFullEcosystemTests : BunitContext
{
    private sealed record Customer(int Id, string Name, string Region, decimal Mrr);

    public sealed class NewCustomer
    {
        public string Name { get; set; } = "";
        public string Region { get; set; } = "";
        public decimal Mrr { get; set; }
    }

    private static readonly FormSchema<NewCustomer> NewCustomerSchema = FormSchema.For<NewCustomer>(s =>
    {
        s.FormKey = "new-customer";
        s.Title = "New Customer";
        s.Field(m => m.Name, f => f.Required().Default("Zephyr"));
        s.Field(m => m.Region, f => f.Default("APAC"));
        s.Field(m => m.Mrr, f => f.Default(65_000m));
    });

    private static readonly DataListSchema<Customer> CustomerSchema = DataListSchema.For<Customer>(s => s
        .RowKey(c => c.Id)
        .RowLabel(c => c.Name)
        .Search(c => c.Name, c => c.Region)
        .Field(c => c.Name, f => f.Key("name").Sortable())
        .Field(c => c.Region, f => f.Key("region").Sortable().Filter(DataListFilter.Option().WithFacets()))
        .Field(c => c.Mrr, f => f.Key("mrr").Sortable())
        .DefaultSort(c => c.Name));

    [Fact]
    public void KlyrooStackCatalog_template_names_are_templates_that_Klyroo_Templates_ships()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Klyroo.Stack.slnx"))) root = root.Parent;
        Assert.NotNull(root);
        var shortNames = Directory.GetFiles(Path.Combine(root.FullName, "templates", "Klyroo.Templates", "content"), "template.json", SearchOption.AllDirectories)
            .Select(path => System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("shortName").GetString())
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(KlyrooStackCatalog.Modules, m => Assert.Contains(m.TemplateShortName, shortNames));
    }

    [Fact]
    public void KlyrooStackCatalog_metadata_is_complete_unique_and_returns_null_for_unknown_components()
    {
        var ids = KlyrooStackCatalog.Modules.Select(m => m.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var module in KlyrooStackCatalog.Modules)
        {
            Assert.False(string.IsNullOrWhiteSpace(module.Id));
            Assert.False(string.IsNullOrWhiteSpace(module.Name));
            Assert.False(string.IsNullOrWhiteSpace(module.UiPackage));
            Assert.NotEmpty(module.KeyComponents);
        }

        Assert.Null(KlyrooStackCatalog.ResolveComponentModule("NonExistentWidget"));
        Assert.Equal("klyroo-table", KlyrooStackCatalog.ResolveComponentModule("KlyDataListTable<Customer>")?.Id);
    }

    [Fact]
    public async Task AddKlyrooStack_registers_what_the_guide_provider_needs()
    {
        Services.AddKlyrooStack();
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo("Server", true));
        var cut = Render<KlyGuideProvider>();

        await cut.InvokeAsync(() => Services.GetRequiredService<GuideService>().StartAsync(new Guide("tour") { Title = "Tour", Steps = [new("one") { Title = "Welcome" }] }));

        Assert.Equal("Welcome", cut.Find("[data-slot=guide-title]").TextContent);
    }

    [Fact]
    public void A_live_query_of_an_app_database_renders_in_the_components_of_the_stack()
    {
        Services.AddKlyrooStack();
        Services.AddKlyrooDB<AppDb>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        var db = Services.GetRequiredService<AppDb>();
        db.Todos.Insert(new(1, "Send the invoice"));
        db.Todos.Insert(new(2, "Call the supplier"));

        var cut = Render<KlyLive<AppDb.Todo>>(p => p
            .Add(l => l.Query, db.Todos.Where(t => !t.Done).OrderBy(t => t.Title))
            .Add(l => l.Empty, "All done")
            .Add(l => l.ChildContent, (RenderFragment<IReadOnlyList<AppDb.Todo>>)(todos => b =>
            {
                b.OpenComponent<KlyBadge>(0);
                b.AddComponentParameter(1, nameof(KlyBadge.Label), string.Join(", ", todos.Select(t => t.Title)));
                b.CloseComponent();
            })));

        Assert.Equal("Call the supplier, Send the invoice", cut.Find("span").TextContent.Trim());
        db.Todos.Update(2, t => t with { Done = true });
        cut.WaitForAssertion(() => Assert.Equal("Send the invoice", cut.Find("span").TextContent.Trim()));
        db.Todos.Delete(1);
        cut.WaitForAssertion(() => Assert.Contains("All done", cut.Markup));
    }

    private sealed class AppDb : LiveDb
    {
        public sealed record Todo(int Id, string Title, bool Done = false);

        public AppDb(LiveDbOptions options) : base(options) => Todos = AddCollection(new CollectionOptions<Todo, int>("todos", t => t.Id));

        public LiveCollection<Todo, int> Todos { get; }
    }

    [Fact]
    public void AddKlyrooStack_mounts_providers_Dashboard_Table_and_Display_together_in_bUnit()
    {
        Services.AddKlyrooStack();
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo("Server", true));

        var formProvider = Render<KlyFormProvider>();
        var fileProvider = Render<KlyFilePreviewProvider>();
        Assert.True(Services.GetRequiredService<FilePreviewService>().IsMounted);

        var dash = new DashboardController("eco");
        dash.AddView("summary", "Summary");
        var dashCut = Render<KlyDashboardPage>(p => p
            .Add(x => x.Dashboard, dash)
            .Add(x => x.Title, "Klyroo Control Center")
            .AddChildContent<KlyDashboardStat>(s => s
                .Add(x => x.Label, "Total MRR")
                .Add(x => x.Value, 240_000)
                .Add(x => x.Compare, 200_000)));
        Assert.Contains("Klyroo Control Center", dashCut.Markup);
        Assert.Contains("+20%", dashCut.Markup);

        Customer[] rows = [new(1, "Acme Corp", "EU", 120_000m), new(2, "Beta Labs", "US", 80_000m)];
        var tableCut = Render(builder =>
        {
            builder.OpenComponent<KlyDataList<Customer>>(0);
            builder.AddAttribute(1, nameof(KlyDataList<Customer>.Schema), CustomerSchema);
            builder.AddAttribute(2, nameof(KlyDataList<Customer>.Items), rows);
            builder.AddAttribute(3, nameof(KlyDataList<Customer>.UrlSync), false);
            builder.AddAttribute(4, nameof(KlyDataList<Customer>.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<KlyDataListTable<Customer>>(0);
                b.AddAttribute(1, nameof(KlyDataListTable<Customer>.ChildContent), (RenderFragment)(cb =>
                {
                    cb.OpenComponent<KlyDataListFieldColumn<Customer>>(0);
                    cb.AddAttribute(1, nameof(KlyDataListFieldColumn<Customer>.Field), "name");
                    cb.AddAttribute(2, nameof(KlyDataListFieldColumn<Customer>.Title), "Customer");
                    cb.CloseComponent();
                }));
                b.CloseComponent();
            }));
            builder.CloseComponent();
        });
        Assert.Contains("Acme Corp", tableCut.Markup);
        Assert.Contains("Beta Labs", tableCut.Markup);

        // Open CSV preview via DI FilePreviewService and verify KlyFilePreviewProvider renders CSV rows
        var previewSvc = Services.GetRequiredService<FilePreviewService>();
        previewSvc.Open(new FilePreviewFile
        {
            Src = "customers.csv",
            Name = "customers.csv",
            Mime = "text/csv",
            Content = "Name,Region,MRR\nAcme Corp,EU,120000\nBeta Labs,US,80000"
        });
        fileProvider.Render();
        Assert.NotNull(fileProvider.Find("[data-slot=renderer-csv]"));
        Assert.Equal(2, fileProvider.FindAll("[data-slot=csv-row]").Count);
        Assert.NotNull(formProvider);
    }

    [Fact]
    public async Task Full_workflow_with_Agent_UndoStack_Query_URL_roundtrip_and_FormService_Drawer()
    {
        Services.AddKlyrooStack();
        JSInterop.Mode = JSRuntimeMode.Loose;

        var accounts = new List<Customer> { new(1, "Acme", "EU", 100_000m) };
        var history = new UndoStack<IReadOnlyList<Customer>>([.. accounts], limit: 10);

        // 1. Add account via FormService Drawer
        var formProvider = Render<KlyFormProvider>();
        var formSvc = Services.GetRequiredService<FormService>();
        var formTask = formSvc.CreateFormAsync(NewCustomerSchema, mode: FormShellMode.Drawer);
        formProvider.Render();
        await formProvider.InvokeAsync(() => formSvc.SubmitActiveFormAsync());
        var outcome = await formTask;
        Assert.True(outcome.IsCompleted);

        var created = outcome.Model!;
        accounts.Add(new Customer(2, created.Name, created.Region, created.Mrr));
        history.Record([.. accounts]);
        Assert.Equal(2, accounts.Count);

        // 2. Roundtrip Query URL state & execute
        var state = new DataListState("", [new FilterRule("region", FilterOperator.IsAnyOf, new FilterValue.List(["APAC"]))], [new DataListSort("mrr", Descending: true)], 1, 10, DataListLayout.Table);
        var pairs = DataListStateQuery.ToQuery(state, CustomerSchema, prefix: "c");
        var restored = DataListStateQuery.FromQuery(pairs.Select(kv => new KeyValuePair<string, string?>(kv.Key, kv.Value)), CustomerSchema, prefix: "c");
        Assert.Equal(state, restored);

        var filtered = CustomerSchema.ExecuteInMemory(accounts, new DataListRequest(DataListPaging.None.Instance, restored.Sort, DataListFilterGroup.And([.. restored.Filters])));
        Assert.Single(filtered.Items);
        Assert.Equal("Zephyr", filtered.Items[0].Name);

        // 3. Undo rollback restores original 1-account snapshot
        var rolledBack = history.Undo();
        Assert.Single(rolledBack);
        Assert.Equal("Acme", rolledBack[0].Name);
    }
}
