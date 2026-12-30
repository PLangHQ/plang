using PLang.Tests.Shared;
using GoalDef = global::app.goal.@this;
using data = global::app.data.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>An app being built, as <c>plang build</c> builds it, from its .goal files on disk to its .pr files. What the
/// decider and the writer would answer is given beside each step (<c>words => formal</c>), so what is tested is what the
/// build makes of an answer.</summary>
internal sealed class Built : IAsyncDisposable
{
    // each step's answers by its words, the first asked first
    private readonly Dictionary<string, Queue<string>> _answer = [];
    private readonly System.IO.MemoryStream _warning = new();

    internal string Folder { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-built-" + System.Guid.NewGuid().ToString("N")[..8]);

    internal global::app.@this App { get; private set; } = null!;
    internal global::app.actor.context.@this User => App.actor.list.User.Context;

    /// <summary>Why each goal that didn't build didn't, by its path.</summary>
    internal Dictionary<string, global::app.error.@this> Error { get; } = [];

    /// <summary>The goals that were asked about, in the order they were built; a cached one isn't among them.</summary>
    internal List<string> Asked { get; } = [];

    /// <summary>What build.goals answered.</summary>
    internal data Goals { get; private set; } = null!;

    /// <summary>How many goals the build said it found.</summary>
    internal int Count { get; private set; }

    /// <summary>What the writer of each goal was sent, by its path.</summary>
    internal Dictionary<string, string> Message { get; } = [];

    internal System.Action<global::app.@this>? With { get; set; }

    internal Built() => System.IO.Directory.CreateDirectory(Folder);

    /// <summary>Each warning of the last build, <c>key: message</c> on a line of its own.</summary>
    internal string Warning => string.Join("\n", System.Text.Encoding.UTF8.GetString(_warning.ToArray())
        .Split('\n', System.StringSplitOptions.RemoveEmptyEntries).Select(line => System.Text.Json.JsonDocument.Parse(line).RootElement)
        .Select(w => $"{w.GetProperty("key").GetString()}: {w.GetProperty("message").GetString()}"));

    internal string At(string file) => System.IO.Path.Combine(Folder, file.TrimStart('/'));

    /// <summary>Writes the .goal at <paramref name="path"/>. A step is <c>words => formal</c>, more than one formal when the
    /// first is to be refused; with no formal the step gets no answer.</summary>
    internal Built Goal(string path, params string[] step)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(At(path))!);
        var words = new List<string>();
        foreach (var each in step)
        {
            var part = each.Split(" => ");
            words.Add(part[0]);
            if (part.Length > 1) _answer[$"{path} {part[0].Trim()}"] = new(part[1..]);
        }
        System.IO.File.WriteAllText(At(path), System.IO.Path.GetFileNameWithoutExtension(path) + "\n"
            + string.Concat(words.Select(each => $"{new string(' ', each.Length - each.TrimStart().Length)}- {each.TrimStart()}\n")));
        return this;
    }

    /// <summary>The steps of a Setup that makes <c>users</c> and <c>orders</c>, whose rows go with their user's.</summary>
    internal static string[] Users =>
    [
        Create("users", "create table users(id integer primary key, name text, email text unique, phone text, status text)"),
        Create("orders", "create table orders(id integer primary key, product text, user integer references users(id) on delete cascade)"),
    ];

    internal static string Create(string table, string sql) => $"create table {table} => {Db("create", sql)}";

    /// <summary>The formal of one db action.</summary>
    internal static string Db(string action, string sql, string rest = "") => $"db.{action}(Sql=\"{sql.Replace("\"", "\\\"")}\"{(rest == "" ? "" : ", " + rest)})";

    /// <summary>A step that makes the data source <paramref name="name"/>, whose tables <paramref name="setup"/> makes, in the
    /// file <paramref name="path"/> when that is said.</summary>
    internal static string Source(string name, string? setup = null, string? path = null)
        => $"create data source {name}{(setup == null ? "" : $", setup goal {setup}")}{(path == null ? "" : $", in \"{path}\"")} => "
            + $"db.source(Name=\"{name}\"{(setup == null ? "" : $", Setup=\"{setup}\"")}{(path == null ? "" : $", Path=\"{path}\"")})";

    /// <summary>A step that sets the data source <paramref name="name"/>.</summary>
    internal static string Set(string name) => $"set data source {name} => db.set(Name=\"{name}\")";

    /// <summary>An app with users and orders of its own, and the data source <paramref name="name"/>, whose goal ShopTables has
    /// the steps <paramref name="setup"/>: a table sale, when none is said.</summary>
    internal static Built Shop(string name = "shop", params string[] setup)
        => new Built().Goal("/Setup.goal", [.. Users, Source(name, "ShopTables")])
            .Goal("/ShopTables.goal", setup.Length > 0 ? setup : [Create("sale", "create table sale(id integer primary key, price number)")]);

    /// <summary>A step that asks a db action, after one for each variable a value of it is (<c>Value={name: %name%}</c>), so
    /// that there is one to take.</summary>
    internal static string[] Step(string words, string action, string sql, string rest = "")
        => [.. System.Text.RegularExpressions.Regex.Matches(rest, @": %(\w+)%").Select(each => each.Groups[1].Value).Distinct()
                .Select(name => $"set %{name}% = \"a\" => variable.set(Name=%{name}%, Value=\"a\")"),
            $"{words} => {Db(action, sql, rest)}"];

    /// <summary>Builds it all, by an app of its own.</summary>
    internal async Task<Built> Build(params string[] file)
    {
        if (App != null) await App.DisposeAsync();
        _warning.SetLength(0);
        Error.Clear();
        Asked.Clear();
        Message.Clear();
        App = global::PLang.Tests.Root.App(Folder).TestSigning().Building();
        With?.Invoke(App);
        App.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(App.actor.list.User.Channel,
            "builder", _warning, ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        if (file.Length > 0) App.actor.list.System.Setting.Set("app.module.build.setting.files", App.actor.list.System.Context.Ok(file.ToList()));
        Goals = await (await User.Action("build.goals(Path=\"/\")")).Start(User);
        if (!Goals.Success) return this;
        // as Build.goal does it: how many there are is said first, and each is taken when the one before it is built
        await User.Variable.Set("goals", Goals);
        var goals = await User.Variable.Get("goals");
        Count = int.Parse((await (await goals.Get("count")).Value())!.ToString()!);
        foreach (var (_, each) in await goals.EnumerateItems()) await Build((GoalDef)(await each.Value())!);
        return this;
    }

    private async Task Build(GoalDef goal)
    {
        var context = User;
        var path = goal.Path!.ToString();
        var cached = await new data("goal", goal, context: context).Get("IsCached");
        if ((await cached.Value())!.ToString() == "true") return;
        Asked.Add(path);
        var isSaved = goal.Step.Items().Any(step => step.IsCached);
        var pick = new Dictionary<string, object?>();
        foreach (var step in goal.Step.Items().Where(step => !step.IsAnswered))
            if (_answer.TryGetValue($"{path} {step.Text}", out var formal))
                foreach (var each in formal)
                    foreach (System.Text.RegularExpressions.Match name in System.Text.RegularExpressions.Regex.Matches(each, @"\b([a-z]+\.[a-zA-Z]+)\("))
                        pick[$"s{step.Index}_{name.Groups[1].Value}"] = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.99 };
        foreach (var step in goal.Step.Items()) await step.Pick.Take(Make.Dict(pick, context), [], context);
        await goal.Step.Scope(context);

        var table = await new global::app.module.build.table(context) { Goal = context.Ok<GoalDef>(goal) }.Start();
        // it ends the build of the goal, before the writer is asked
        if (!table.Success)
        {
            Error[path] = table.Error!;
            return;
        }
        Message[path] = await Render(goal, table);

        // the second time only what was refused is asked again, and answered as it was when there is no other answer
        data matched = null!;
        for (var turn = 0; turn < 2; turn++)
        {
            matched = await Match(goal, turn);
            // the decider was never asked about a saved step that is opened again, so it is asked now, and says yes
            if (isSaved && matched.Success && await matched.Value() is global::app.type.item.list.@this { CountRaw: > 0 } asked)
                matched = await Match(goal, turn, Make.Dict(asked.Items(context).Select(each => each.Peek().Clr<global::app.goal.step.question.@this>()!)
                    .ToDictionary(each => each.Id, _ => (object?)new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.99 }), context));
            if (matched.Success) break;
        }
        // a question left for the decider is a mistake in the test: its words don't say what its answer does
        if (matched.Success && await matched.Value() is global::app.type.item.list.@this { CountRaw: > 0 } question)
            throw new System.InvalidOperationException($"{path} has a question left: {(await global::app.View.Store.Text(context.Ok(question), context))}");
        if (!matched.Success) Error[path] = matched.Error!;
        await (await new global::app.module.build.code.Default().Fold(new global::app.module.build.fold(context) { Goal = context.Ok<GoalDef>(goal) })).IsSuccess();
        var saved = await new global::app.module.build.code.Default().GoalsSave(new global::app.module.build.goalsSave(context) { Goal = context.Ok<GoalDef>(goal) });
        // a goal with a step that isn't built may not be one that can be saved
        if (!Error.ContainsKey(path)) await saved.IsSuccess();
    }

    // the builder's own template, with what its step has set for it
    private async Task<string> Render(GoalDef goal, data table)
    {
        var context = User;
        await context.Variable.Set(new data("goal", goal, context: context));
        await context.Variable.Set(new data("modules", App.module.list, context: context));
        await context.Variable.Set(new data("tables", table.Peek(), context: context));
        var root = System.AppContext.BaseDirectory;
        while (!System.IO.Directory.Exists(System.IO.Path.Combine(root, "os", "system"))) root = System.IO.Path.GetDirectoryName(root)!;
        var rendered = await new global::app.module.ui.code.Fluid().Render(new global::app.module.ui.Render(context)
        {
            Template = (global::app.type.item.text.@this)System.IO.File.ReadAllText(System.IO.Path.Combine(root, "os/system/builder/llm/templates/properties.template")),
            IsFile = (global::app.type.item.@bool.@this)false,
        });
        await rendered.IsSuccess();
        return (await rendered.Value())!.ToString()!;
    }

    private async Task<data> Match(GoalDef goal, int turn, global::app.type.item.dict.@this? confirmed = null)
    {
        var line = new List<string>();
        foreach (var step in goal.Step.Items())
            if ((!step.IsAnswered || turn > 0 && step.Code.Count == 0) && _answer.TryGetValue($"{goal.Path} {step.Text}", out var formal))
                line.Add($"[{step.Index}] {(formal.Count > 1 ? formal.Dequeue() : formal.Peek())}");
        return await new global::app.module.build.code.Default().Match(new global::app.module.build.match(User)
        {
            Goal = User.Ok<GoalDef>(goal),
            Answer = User.Ok<global::app.type.item.text.@this>(string.Join("\n", line)),
            Confirmed = confirmed == null ? null : User.Ok<global::app.type.item.dict.@this>(confirmed),
        });
    }

    /// <summary>What the .pr of <paramref name="path"/> says a step touches, as json: its last one, or the one
    /// <paramref name="last"/> before it. Null when it says nothing.</summary>
    internal string? Touches(string path, int last = 0)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        var pr = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(At(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, ".build", name + ".pr"))))!;
        return pr["step"]!.AsArray()[^(last + 1)]!["code"]![0]!["property"]!.AsArray().Single(each => (string?)each!["name"] == "Sql")!["properties"]?["table"]?.ToJsonString();
    }

    /// <summary>Every file under it that is no .goal and no .pr.</summary>
    internal string[] Files => [.. System.IO.Directory.GetFiles(Folder, "*", System.IO.SearchOption.AllDirectories)
        .Where(each => !each.EndsWith(".goal") && !each.EndsWith(".pr"))];

    /// <summary>Everything that is wrong with the goal at <paramref name="path"/>, its causes too.</summary>
    internal string Why(string path) => Error.TryGetValue(path, out var error) ? $"{error.Message}" : "";

    public async ValueTask DisposeAsync()
    {
        if (App != null) await App.DisposeAsync();
        System.IO.Directory.Delete(Folder, true);
    }
}
