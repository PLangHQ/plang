using PLang.Tests;
using PLang.Tests.Shared;
using Action = global::app.goal.step.action.@this;

namespace Bench.mode.db.program;

/// <summary>A program as a developer has it: a folder with its goals and their .pr files, which an app made on the folder
/// reads from disk. The goals are made in C#, so no builder is needed.</summary>
internal sealed class @this : IAsyncDisposable
{
    private readonly born.@this _born;
    // whose context the steps are made with; it runs nothing
    private readonly global::app.@this _writer;

    internal folder.@this Folder { get; } = new();

    internal @this(born.@this born)
    {
        _born = born;
        _writer = born.Root(Folder.Path).Testing();
    }

    private global::app.actor.context.@this Writer => _writer.actor.list.User.Context;

    /// <summary>The database the program's steps write in, once a start has made it.</summary>
    internal string Database => Folder.At(".data/.db/data/data.sqlite");

    /// <summary>Writes the goal <paramref name="name"/> and its .pr, as a build leaves them.</summary>
    internal async Task Goal(string name, params Make.StepDef[] step)
    {
        var goal = Make.Goal(Writer, name, $"/{name}.goal", step);
        Directory.CreateDirectory(Folder.At(".build"));
        await File.WriteAllTextAsync(Folder.At($"{name}.goal"), name + "\n" + string.Concat(goal.Step.Items().Select(each => $"- {each.Text}\n")));
        await File.WriteAllTextAsync(Folder.At($".build/{name.ToLowerInvariant()}.pr"), await Writer.Pr(goal));
    }

    /// <summary>A goal whose step, of <paramref name="action"/>, is there <paramref name="times"/> times.</summary>
    internal Task Repeated(string name, int times, params Action[] action)
        => Goal(name, Enumerable.Range(0, times).Select(at => Make.Step($"{name} {at}", action)).ToArray());

    /// <summary>An app made on the folder as <c>plang</c> makes one there, not started.</summary>
    internal global::app.@this App() => _born.Root(Folder.Path, global::app.Wiring.console);

    /// <summary>A new app, started and disposed: what <c>plang</c> in the folder does.</summary>
    internal async Task Start()
    {
        await using var app = App();
        Must(await app.Start());
    }

    /// <summary>The goal <paramref name="name"/> read from its .pr in <paramref name="app"/>.</summary>
    internal static async Task<global::app.goal.@this> Read(global::app.@this app, string name)
    {
        var loaded = await app.goal.Load($"/{name}.goal");
        Must(loaded);
        return (global::app.goal.@this)(await loaded.Value())!;
    }

    // ---- its steps

    internal Make.StepDef Step(string text, params Action[] action) => Make.Step(text, action);

    internal Action Create(string sql) => Make.Action(Writer, "db", "create", ("Sql", sql));

    internal Action Insert(string sql, params (string Name, object? Value)[] value) => Db("insert", sql, value);

    internal Action Select(string sql, params (string Name, object? Value)[] value) => Db("select", sql, value);

    /// <summary>A select of one row (<c>return 1</c>).</summary>
    internal Action One(string sql, params (string Name, object? Value)[] value) => Db("select", sql, value, one: true);

    internal Action Update(string sql, params (string Name, object? Value)[] value) => Db("update", sql, value);

    /// <summary>An insert of a whole list, each of its <paramref name="field"/>s the column of the same name.</summary>
    internal Action List(string sql, string row, string field) => Make.Action(Writer, "db", "insert", ("Sql", sql), ("Row", row),
        ("Field", field.Split(", ").ToDictionary(each => each, each => (object?)each)));

    internal Action Set(string name, object? value)
        => Make.Action(Writer, "variable", "set", Make.Param(Writer, "Name", $"%{name}%", "variable"), ("Value", value));

    internal Action Write(string data) => Make.Action(Writer, "output", "write", ("Data", data));

    internal Action Foreach(string list, string item) => Make.Action(Writer, "loop", "foreach",
        ("Collection", $"%{list}%"), Make.Param(Writer, "Item", $"%{item}%", "variable"));

    private Action Db(string action, string sql, (string Name, object? Value)[] value, bool one = false)
        => Make.Action(Writer, "db", action, [("Sql", sql),
            .. value.Length > 0 ? [("Value", value.ToDictionary(each => each.Name, each => each.Value))] : Array.Empty<(string, object?)>(),
            .. one ? [("One", true)] : Array.Empty<(string, object?)>()]);

    internal Action Call(string goal) => Make.Action(Writer, "goal", "call", ("Name", goal));

    /// <summary>Says the data source <paramref name="name"/>, whose tables the goal <paramref name="setup"/> makes.</summary>
    internal Action Source(string name, string setup) => Make.Action(Writer, "db", "source", Make.Param(Writer, "Name", name, "db.name"), ("Setup", setup));

    /// <summary>Sets the data source <paramref name="name"/>.</summary>
    internal Action On(string name) => Make.Action(Writer, "db", "set", Make.Param(Writer, "Name", name, "db.name"));

    /// <summary><paramref name="action"/> with the data source <paramref name="name"/> said in it.</summary>
    internal Action In(string name, Action action)
    {
        action.Property.Add(Make.Property((global::app.data.@this)Make.Param(Writer, "Source", name, "db.name").value!));
        return action;
    }

    internal static void Must(global::app.data.@this answer)
    {
        if (!answer.Success) throw new InvalidOperationException(answer.Error!.Message);
    }

    public async ValueTask DisposeAsync()
    {
        await _writer.DisposeAsync();
        Folder.Dispose();
    }
}
