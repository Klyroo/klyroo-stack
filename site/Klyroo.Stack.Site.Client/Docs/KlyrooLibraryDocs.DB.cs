using Klyroo.DB;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class KlyrooLibraryDocs
{
    private static LibraryDocTree BuildDb() => new(
        "db", "Klyroo.DB", "#2563eb",
        [
            new("", "Introduction & How It Works", "Getting Started",
                "A client database for .NET: typed collections in sync with an API or a server push, live LINQ queries over them, and writes that show before the server has answered.",
                [
                    new("overview", "What is Klyroo.DB?",
                        Paragraphs:
                        [
                            "A LiveDb holds collections: one typed set of rows per kind of data. A collection loads its rows with a request, receives them from a stream, or keeps them local. Components never call the API: they observe a query.",
                            "A query is written in LINQ, with where, join, group by and orderby. Its view holds the rows. When a row changes, only the rows of the view that it concerns are updated: the query does not run again.",
                            "Insert, Update and Delete show at once in every view, then the request leaves. If the server refuses, the change is undone and TransactionFailed is raised."
                        ]),
                    new("packages", "Packages",
                        TableHeaders: ["Package", "Primary Exports", "Compatibility"],
                        TableRows:
                        [
                            new("Klyroo.DB.Core", "LiveDb, LiveCollection, LiveQuery, LiveView, LiveTransaction", "No dependency · IsAotCompatible=true · IsTrimmable=true"),
                            new("Klyroo.DB", "LiveComponentBase, KlyLive, KlyDbConnection, BrowserLiveStorage, AddKlyrooDB()", "Interactive Server, WebAssembly, Auto, .NET MAUI Blazor Hybrid"),
                            new("Klyroo.DB.Sqlite", "SqliteLiveStorage", "Android, iOS, Mac Catalyst, Windows, Linux, macOS. Not in Klyroo.Stack: add it for an offline app outside the browser.")
                        ],
                        Callout: "The guides, the concepts and the API reference are at https://db.klyroo.xyz/."),
                    new("query-or-db", "Klyroo.Query or Klyroo.DB?",
                        Paragraphs:
                        [
                            "Klyroo.Query describes a request, so that a server filters, sorts and pages a set too large to load. Klyroo.DB keeps the rows on the client and queries them there, so that a page reacts at once. An app can use both."
                        ])
                ]),

            new("installation", "Installation & Setup", "Getting Started",
                "Add the package, write the class of your database and register it. Klyroo.Stack already brings the package with it.",
                [
                    new("install", "1. Install the Package",
                        CodeSamples: [new("Terminal", "dotnet add package Klyroo.DB --prerelease")]),
                    new("database", "2. Declare the Database",
                        Paragraphs: ["Rows are records with a key. Create the key on the client, with Guid.CreateVersion7(), so that a row can be changed before the first answer."],
                        CodeSamples:
                        [
                            new("AppDb.cs", """
                                public sealed record Todo(Guid Id, string Title, bool Done = false);

                                public sealed class AppDb : LiveDb
                                {
                                    public AppDb(LiveDbOptions options, HttpClient http) : base(options) =>
                                        Todos = AddCollection(new QueryCollectionOptions<Todo, Guid>
                                        {
                                            Name = "todos",
                                            Key = t => t.Id,
                                            Fetch = async ct => await http.GetFromJsonAsync<Todo[]>("api/todos", ct),
                                            OnInsert = async (m, ct) => (await http.PostAsJsonAsync("api/todos", m.Rows, ct)).EnsureSuccessStatusCode(),
                                            OnUpdate = async (m, ct) => (await http.PutAsJsonAsync("api/todos", m.Rows, ct)).EnsureSuccessStatusCode(),
                                        });

                                    public LiveCollection<Todo, Guid> Todos { get; }
                                }
                                """)
                        ]),
                    new("di", "3. Register It",
                        Paragraphs: ["The database is a class of your app, so AddKlyrooStack() does not register it. In an app with a WebAssembly client, register it in both projects."],
                        CodeSamples: [new("Program.cs", "builder.Services.AddKlyrooDB<AppDb>();")],
                        Callout: "On a server the database is scoped, one per circuit, because it holds what one user may see. Never make it a singleton there."),
                    new("first-query", "4. Observe a Query",
                        CodeSamples:
                        [
                            new("Todos.razor", """
                                @inherits LiveComponentBase
                                @inject AppDb Db

                                <ul>
                                    @foreach (var todo in _open.Rows)
                                    {
                                        <li @key="todo.Id">
                                            <KlyButton Label="Done" OnClick="() => Db.Todos.Update(todo.Id, t => t with { Done = true })" />
                                            @todo.Title
                                        </li>
                                    }
                                </ul>

                                @code {
                                    private LiveView<Todo> _open = default!;

                                    protected override void OnInitialized() =>
                                        _open = Observe(from t in Db.Todos where !t.Done orderby t.Title select t);
                                }
                                """)
                        ])
                ]),

            new("writes", "Writes & Transactions", "Guides",
                "What happens between a write and the answer of the server, and how several rows change as one.",
                [
                    new("refused", "A Refused Write",
                        Paragraphs: ["The change is undone in every view. Tell the user why, once, in the layout."],
                        CodeSamples:
                        [
                            new("MainLayout.razor", """
                                protected override void OnInitialized() => Db.TransactionFailed += OnFailed;

                                private void OnFailed(object? sender, LiveTransaction transaction) =>
                                    _ = InvokeAsync(() => _toaster.Add(transaction.Error!.Message));
                                """)
                        ]),
                    new("transaction", "Several Rows as One",
                        Paragraphs: ["The writes show at once and nothing is sent before the commit. Without a commit, they are undone."],
                        CodeSamples:
                        [
                            new("NewProject.razor.cs", """
                                using var tx = Db.BeginTransaction();
                                Db.Projects.Insert(project, tx);
                                Db.Tasks.InsertRange(tasks, tx);
                                await tx.CommitAsync();
                                """)
                        ]),
                    new("typing", "Save While the User Types",
                        CodeSamples:
                        [
                            new("Note.razor", """
                                _typing = Db.Debounce(TimeSpan.FromMilliseconds(500));

                                private void OnInput(string text) => _typing.Run(tx => Db.Notes.Update(NoteId, n => n with { Text = text }, tx));
                                """)
                        ])
                ]),

            new("offline", "Work Offline", "Guides",
                "Give the database a storage: the rows of the last run show at the start, and the writes wait for the network, even after a restart.",
                [
                    new("collection", "1. Keep the Rows",
                        CodeSamples:
                        [
                            new("AppDb.cs", """
                                [JsonSerializable(typeof(Todo))]
                                public sealed partial class AppJson : JsonSerializerContext;

                                // in the options of the collection
                                PersistWith = AppJson.Default.Todo,
                                """)
                        ]),
                    new("storage", "2. Choose the Storage",
                        CodeSamples:
                        [
                            new("Program.cs (Blazor WebAssembly)", """
                                builder.Services.AddKlyrooDB<AppDb>((services, options) =>
                                    options.Storage = new BrowserLiveStorage(services.GetRequiredService<IJSRuntime>(), "app"));
                                """),
                            new("MauiProgram.cs (with Klyroo.DB.Sqlite)", """
                                builder.Services.AddKlyrooDB<AppDb>(
                                    (_, options) => options.Storage = new SqliteLiveStorage(Path.Combine(FileSystem.AppDataDirectory, "app.db")),
                                    ServiceLifetime.Singleton);
                                """)
                        ]),
                    new("resume", "3. Resume",
                        Paragraphs: ["KlyDbConnection, once in the layout, sends the waiting writes when the browser is online again or the page visible again. In .NET MAUI, call db.Resume() from ConnectivityChanged."],
                        CodeSamples: [new("MainLayout.razor", """<KlyDbConnection Db="Db" />""")],
                        Callout: "The server can receive the same write twice, when a connection is cut after it stored it. Make the handlers idempotent, or send the id of the transaction.")
                ]),

            MauiAndAotPage("Klyroo.DB", "Klyroo.DB.Core", "Klyroo.DB", "builder.Services.AddKlyrooDB<AppDb>(lifetime: ServiceLifetime.Singleton);", """
                using Klyroo.DB;

                // The same LiveDb without a page: bind the view to a native CollectionView.
                using var open = db.Todos.Where(t => !t.Done).OrderBy(t => t.Title).Observe();
                TodoList.ItemsSource = open.ToObservableList();
                """),

            new("api", "API Reference", "Reference",
                "The main types of the headless core and the components of Klyroo.DB.",
                [
                    new("types", "Main Types",
                        TableHeaders: ["Type", "Package", "Role"],
                        TableRows:
                        [
                            new("LiveDb", "Klyroo.DB.Core", "The database: its collections, its transactions and the event of a refused write."),
                            new("LiveCollection<T, TKey>", "Klyroo.DB.Core", "Rows with a key: Insert, Update, Delete, IsPending, RefreshAsync, ApplyFromServer."),
                            new("QueryCollectionOptions<T, TKey>", "Klyroo.DB.Core", "A collection loaded by a request."),
                            new("StreamCollectionOptions<T, TKey>", "Klyroo.DB.Core", "A collection pushed by a server: SignalR, server-sent events, gRPC."),
                            new("LiveQuery<T>", "Klyroo.DB.Core", "A LINQ query over collections: Where, Select, Join, LeftJoin, GroupBy, OrderBy, Skip, Take."),
                            new("LiveView<T>", "Klyroo.DB.Core", "The rows of an observed query, kept up to date."),
                            new("LiveTransaction", "Klyroo.DB.Core", "Writes that succeed or fail together."),
                            new("LiveComponentBase", "Klyroo.DB", "The base of a component that observes queries."),
                            new("KlyLive<T>", "Klyroo.DB", "Observes a query and renders alone, with slots for loading, empty and failed."),
                            new("KlyDbConnection", "Klyroo.DB", "Resumes the database when the browser is back online."),
                            new("BrowserLiveStorage", "Klyroo.DB", "Keeps rows and waiting writes in IndexedDB.")
                        ])
                ],
                ApiTypes: [typeof(KlyLive<object>), typeof(KlyDbConnection)]),
        ]);
}
