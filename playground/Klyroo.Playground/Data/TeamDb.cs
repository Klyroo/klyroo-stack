using System.Text.Json.Serialization;

namespace Klyroo.Playground.Data;

public sealed record ProjectTask(Guid Id, string Title, Guid PersonId, int Hours, bool Done = false);

public sealed record Person(Guid Id, string Name);

[JsonSerializable(typeof(ProjectTask))]
[JsonSerializable(typeof(Person))]
public sealed partial class TeamJson : JsonSerializerContext;

/// <summary>The client database of the Klyroo.DB playground: tasks and people, in sync with <see cref="TeamServer"/>.</summary>
public sealed class TeamDb : LiveDb
{
    public TeamDb(LiveDbOptions options, TeamServer server) : base(options)
    {
        Tasks = AddCollection(new QueryCollectionOptions<ProjectTask, Guid>
        {
            Name = "tasks",
            Key = t => t.Id,
            Fetch = server.GetTasksAsync,
            OnInsert = SaveTasksAsync,
            OnUpdate = SaveTasksAsync,
            PersistWith = TeamJson.Default.ProjectTask,
        });
        People = AddCollection(new QueryCollectionOptions<Person, Guid>
        {
            Name = "people",
            Key = p => p.Id,
            Fetch = server.GetPeopleAsync,
            OnInsert = async (m, ct) =>
            {
                foreach (var person in m.Rows) await server.PutAsync(person, ct);
                m.Confirm();
            },
            PersistWith = TeamJson.Default.Person,
        });

        // The server stores exactly what it receives, so Confirm saves the request that would load the tasks again.
        async Task SaveTasksAsync(MutationContext<ProjectTask, Guid> m, CancellationToken ct)
        {
            foreach (var task in m.Rows) await server.PutAsync(task, ct);
            m.Confirm();
        }
    }

    public LiveCollection<ProjectTask, Guid> Tasks { get; }

    public LiveCollection<Person, Guid> People { get; }
}

/// <summary>A server simulated in the browser: it answers after a delay, and can refuse a write or be out of reach.</summary>
public sealed class TeamServer
{
    private const int LogLength = 8;
    private static readonly Person Ana = new(Id(1), "Ana"), Ben = new(Id(2), "Ben"), Chloe = new(Id(3), "Chloe");

    /// <summary>The task the page renames while the visitor types.</summary>
    public static readonly Guid FirstTask = Id(11);

    private readonly Dictionary<Guid, Person> _people = new[] { Ana, Ben, Chloe }.ToDictionary(p => p.Id);
    private readonly Dictionary<Guid, ProjectTask> _tasks = new ProjectTask[]
    {
        new(FirstTask, "Send the invoice", Ana.Id, 2),
        new(Id(12), "Call the supplier", Ben.Id, 1),
        new(Id(13), "Review the contract", Ana.Id, 5),
        new(Id(14), "Plan the workshop", Chloe.Id, 3),
        new(Id(15), "Order the badges", Ben.Id, 1, Done: true),
        new(Id(16), "Write the release note", Chloe.Id, 4),
    }.ToDictionary(t => t.Id);
    private readonly List<string> _log = [];
    private int _turn;

    /// <summary>The names of the people the sample starts with.</summary>
    public static IReadOnlyList<string> Names { get; } = [Ana.Name, Ben.Name, Chloe.Name];

    /// <summary>How long a request takes, in milliseconds. None until the page sets it, so that the sample starts with its rows.</summary>
    public int Latency { get; set; }

    /// <summary>Whether every write is refused.</summary>
    public bool Refuses { get; set; }

    /// <summary>Whether the network is there.</summary>
    public bool Online { get; set; } = true;

    /// <summary>The last requests, the most recent first.</summary>
    public IReadOnlyList<string> Log => _log;

    /// <summary>Raised when <see cref="Log"/> changes.</summary>
    public event Action? Changed;

    public async Task<IEnumerable<ProjectTask>?> GetTasksAsync(CancellationToken ct)
    {
        await AnswerAsync("GET tasks", ct);
        return _tasks.Values.ToArray();
    }

    public async Task<IEnumerable<Person>?> GetPeopleAsync(CancellationToken ct)
    {
        await AnswerAsync("GET people", ct);
        return _people.Values.ToArray();
    }

    public async Task PutAsync(ProjectTask task, CancellationToken ct)
    {
        await AnswerAsync($"PUT task \"{task.Title}\"", ct, isWrite: true);
        _tasks[task.Id] = task;
    }

    public async Task PutAsync(Person person, CancellationToken ct)
    {
        await AnswerAsync($"PUT person \"{person.Name}\"", ct, isWrite: true);
        _people[person.Id] = person;
    }

    /// <summary>A colleague adds an hour to an open task, each time another one. Null when every task is done.</summary>
    public ProjectTask? WriteAsColleague()
    {
        var open = _tasks.Values.Where(t => !t.Done).ToList();
        if (open.Count == 0) return null;
        var task = open[_turn++ % open.Count];
        task = _tasks[task.Id] = task with { Hours = task.Hours + 1 };
        Write($"PUSH task \"{task.Title}\", {task.Hours} h");
        return task;
    }

    private async Task AnswerAsync(string request, CancellationToken ct, bool isWrite = false)
    {
        if (Online) await Task.Delay(Latency, ct);
        if (!Online)
        {
            Write($"{request}: no network");
            throw new HttpRequestException("The network is off.");
        }
        if (isWrite && Refuses)
        {
            Write($"{request}: 422, refused");
            throw new InvalidOperationException("The server refused this change.");
        }
        Write($"{request}: OK");
    }

    private void Write(string line)
    {
        _log.Insert(0, line);
        if (_log.Count > LogLength) _log.RemoveAt(LogLength);
        Changed?.Invoke();
    }

    private static Guid Id(byte number) => new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, number);
}

public static class TeamDbServices
{
    /// <summary>Registers the sample database and its simulated server. The storage in memory keeps the writes that wait for the network.</summary>
    public static IServiceCollection AddTeamDb(this IServiceCollection services) =>
        services.AddScoped<TeamServer>().AddKlyrooDB<TeamDb>((_, options) => options.Storage = new MemoryLiveStorage());
}
