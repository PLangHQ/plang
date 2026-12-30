using PLang.Tests.Shared;
using act = global::app.goal.step.action.@this;
using context = global::app.actor.context.@this;
using raw = SQLitePCL.raw;
using StepDef = PLang.Tests.Shared.Make.StepDef;

namespace PLang.Tests.App.Modules.db;

/// <summary>A program with a database, on disk as a developer has it: a folder with its goals, built, and an app that is
/// started in it, each start an app of its own.</summary>
internal sealed class Program : IAsyncDisposable
{
    private readonly global::app.@this _writer;
    private readonly System.IO.MemoryStream _error = new();

    internal string Folder { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-program-" + System.Guid.NewGuid().ToString("N")[..8]);

    /// <summary>The app of the last start.</summary>
    internal global::app.@this App { get; private set; } = null!;

    internal context User => App.actor.list.User.Context;

    /// <summary>Whose context the steps written for it are made with.</summary>
    internal context Writer => _writer.actor.list.User.Context;

    internal Program()
    {
        System.IO.Directory.CreateDirectory(Folder);
        _writer = global::PLang.Tests.Parent.App(Folder).TestSigning();
    }

    /// <summary>A program whose Setup is <paramref name="setup"/>, started once.</summary>
    internal static async Task<Program> With(params Func<Program, StepDef>[] setup)
    {
        var program = new Program();
        await program.Goal("/Setup.goal", setup);
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        return program;
    }

    internal string At(string file) => System.IO.Path.Combine(Folder, file);

    internal string Database => At(".data/.db/data/data.sqlite");

    /// <summary>Everything written on the error channel of the last start.</summary>
    internal string Error => System.Text.Encoding.UTF8.GetString(_error.ToArray());

    /// <summary>Writes the goal at <paramref name="path"/> and its .pr, as a build leaves them.</summary>
    internal async Task Goal(string path, params Func<Program, StepDef>[] step)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        var goal = Make.Goal(Writer, name, path, step.Select(each => each(this)).ToArray());
        var source = At(path.TrimStart('/'));
        var build = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(source)!, ".build");
        System.IO.Directory.CreateDirectory(build);
        await System.IO.File.WriteAllTextAsync(source, name + "\n" + string.Concat(goal.Step.Items().Select(each => $"- {each.Text}\n")));
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(build, name.ToLowerInvariant() + ".pr"), await Writer.Pr(goal));
    }

    /// <summary>An app made in the folder, not started.</summary>
    internal async Task<global::app.@this> Made()
    {
        if (App != null) await App.DisposeAsync();
        _error.SetLength(0);
        App = global::PLang.Tests.Root.App(Folder).TestSigning();
        App.actor.list.User.Channel.Register(new StreamChannel(App.actor.list.User.Channel,
            global::app.channel.list.@this.Error, _error, ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        return App;
    }

    /// <summary>Starts it, as <c>plang</c> does in its folder.</summary>
    internal async Task<global::app.data.@this> Start() => await (await Made()).Start();

    /// <summary>Runs a goal of <paramref name="step"/> in the app that is started, read as its .pr is.</summary>
    internal Task<global::app.data.@this> Run(params Func<Program, StepDef>[] step) => Run(User, step);

    internal async Task<global::app.data.@this> Run(context context, params Func<Program, StepDef>[] step)
    {
        var goal = await RealGoalLoad.ViaChannel(App, Make.Goal(Writer, "Asked", step.Select(each => each(this)).ToArray()));
        return await goal.Start(context);
    }

    // what the file has, asked past plang
    internal string Ask(string sql)
    {
        if (raw.sqlite3_open_v2(Database, out var handle, raw.SQLITE_OPEN_READONLY, null) != raw.SQLITE_OK) return "no database";
        try
        {
            var code = raw.sqlite3_prepare_v2(handle, sql, out var statement);
            if (code != raw.SQLITE_OK) return raw.sqlite3_errmsg(handle).utf8_to_string();
            var said = new List<string>();
            while (raw.sqlite3_step(statement) == raw.SQLITE_ROW)
                said.Add(string.Join(" ", Enumerable.Range(0, raw.sqlite3_column_count(statement)).Select(i => raw.sqlite3_column_text(statement, i).utf8_to_string())));
            raw.sqlite3_finalize(statement);
            return string.Join(",", said);
        }
        finally { raw.sqlite3_close_v2(handle); }
    }

    // ---- its steps

    internal static Func<Program, StepDef> Create(string sql, string? text = null)
        => program => Make.Step(text ?? sql, Make.Action(program.Writer, "db", "create", ("Sql", sql)));

    internal static Func<Program, StepDef> Insert(string sql, params (string Name, object? Value)[] value) => InsertTo(null, sql, value);

    /// <summary>An insert whose id goes to the variable <paramref name="to"/>.</summary>
    internal static Func<Program, StepDef> InsertTo(string? to, string sql, params (string Name, object? Value)[] value)
        => program => Step(program, "insert", to, [("Sql", sql), .. Value(value)]);

    /// <summary>A select whose rows go to the variable <paramref name="to"/>.</summary>
    internal static Func<Program, StepDef> Select(string to, string sql, params (string Name, object? Value)[] value)
        => program => Step(program, "select", to, [("Sql", sql), .. Value(value)]);

    /// <summary>A select of one row, which goes to the variable <paramref name="to"/>.</summary>
    internal static Func<Program, StepDef> One(string to, string sql, params (string Name, object? Value)[] value)
        => program => Step(program, "select", to, [("Sql", sql), ("One", true), .. Value(value)]);

    /// <summary>The db action <paramref name="action"/>, whose answer goes to the variable <paramref name="to"/> when it is said.</summary>
    internal static Func<Program, StepDef> Sql(string action, string? to, string sql, params (string Name, object? Value)[] value)
        => program => Step(program, action, to, [("Sql", sql), .. Value(value)]);

    /// <summary>The db action <paramref name="action"/> for a list or a form, <paramref name="row"/>, each name in the SQL the
    /// field that <paramref name="field"/> says (<c>name=title, price</c>), or what is the same for every row.</summary>
    internal static Func<Program, StepDef> Each(string action, string? to, string sql, object? row, string field, params (string Name, object? Value)[] value)
        => program => Step(program, action, to, [("Sql", sql), ("Row", row),
            ("Field", field.Split(", ").Select(each => each.Split('=')).ToDictionary(each => each[0], each => (object?)each[^1])), .. Value(value)]);

    /// <summary>What the variable <paramref name="name"/> has, as C# has it: a list as its values with commas between.</summary>
    internal async Task<object?> Has(string name)
    {
        var item = await (await User.Variable.Get(name)).Value();
        return item is global::app.type.item.list.@this list
            ? string.Join(",", list.Items(User).Select(each => each.Peek().Clr<object>())) : item?.Clr<object>();
    }

    /// <summary>The variable <paramref name="name"/> set to <paramref name="value"/>.</summary>
    internal static Func<Program, StepDef> Set(string name, object? value) => program => Make.Step($"set %{name}%", Set(program, name, value));

    /// <summary>A step that asks <paramref name="module"/>'s <paramref name="action"/>.</summary>
    internal static Func<Program, StepDef> Do(string module, string action, params (string, object?)[] property)
        => program => Make.Step($"{module} {action} {string.Join(" ", property.Select(each => each.Item2))}", Make.Action(program.Writer, module, action, property));

    /// <summary><paramref name="step"/> with <paramref name="text"/> for its words, and the clauses <paramref name="clause"/> makes after it.</summary>
    internal static Func<Program, StepDef> Says(string text, Func<Program, StepDef> step, params Func<Program, act>[] clause)
        => program => Make.Step(text, [.. step(program).Actions, .. clause.Select(each => each(program))]);

    private static StepDef Step(Program program, string action, string? to, (string, object?)[] property)
        => to == null ? Make.Step(Text(property), Make.Action(program.Writer, "db", action, property))
            : Make.Step(Text(property), Make.Action(program.Writer, "db", action, property), Set(program, to, "%!data%"));

    // the words of a step name its values, so two that add different rows are two steps
    private static string Text((string, object?)[] property) => string.Join(" ", property.Select(each => each.Item2 is Dictionary<string, object?> value
        ? string.Join(", ", value.Select(one => $"{one.Key}={one.Value}")) : each.Item2));

    private static act Set(Program program, string name, object? value)
        => Make.Action(program.Writer, "variable", "set", Make.Param(program.Writer, "Name", $"%{name}%", "variable"), ("Value", value));

    private static (string, object?)[] Value((string Name, object? Value)[] value)
        => value.Length == 0 ? [] : [("Value", value.ToDictionary(each => each.Name, each => each.Value))];

    public async ValueTask DisposeAsync()
    {
        if (App != null) await App.DisposeAsync();
        await _writer.DisposeAsync();
        System.IO.Directory.Delete(Folder, true);
    }
}
