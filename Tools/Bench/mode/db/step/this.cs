using PLang.Tests.Shared;
using Action = global::app.goal.step.action.@this;

namespace Bench.mode.db.step;

/// <summary>The same work said in a goal's steps, which are read from a .pr as a program's are: what an action adds is the
/// difference to the statement alone. The program's own database is in memory here, as a test's is.</summary>
internal sealed class @this
{
    /// <summary>How many times a goal has its step, so what the goal itself costs is spread over them.</summary>
    internal const int Times = 100;

    private readonly global::app.actor.context.@this _context;
    private global::app.goal.@this _insert = null!, _one = null!, _loop = null!;

    private @this(global::app.actor.context.@this context) => _context = context;

    /// <summary>The goals read, and the table made by a step of Setup, whose columns are <paramref name="table"/>'s.</summary>
    internal static async Task<@this> Made(global::app.@this app, string table)
    {
        var context = app.actor.list.User.Context;
        var step = new @this(context);
        var setup = await step.Read("Setup", 1, step.Do("create", $"create table bought {table}"));
        Must(await setup.Start(context, null, new global::app.goal.setup.run.@this(app.goal.list.Setup, [])));

        await context.Variable.Set("name", "product number 1");
        await context.Variable.Set("price", 0.25m);
        await context.Variable.Set("sold", true);
        await context.Variable.Set("created", DateTimeOffset.UtcNow);
        await context.Variable.Set("all", Enumerable.Range(0, db.@this.Loop).Select(each => (object?)(long)each).ToList());
        var insert = step.Do("insert", "insert into bought(id, name, price, sold, created) values (@id, @name, @price, @sold, @created)",
            ("name", "%name%"), ("price", "%price%"), ("sold", "%sold%"), ("created", "%created%"));
        Must(await (await step.Read("First", 1, insert, step.To("id", "%!data%"))).Start(context));

        step._insert = await step.Read("Insert", Times, insert);
        step._one = await step.Read("One", Times, step.Do("select", "select * from bought where id = @id", ("id", "%id%")));
        step._loop = await step.Read("Loop", 1, Make.Action(context, "loop", "foreach",
            ("Collection", "%all%"), Make.Param(context, "Item", "%each%", "variable")), insert);
        return step;
    }

    /// <summary>A hundred rows put in, a step for each.</summary>
    internal async Task Insert() => Must(await _insert.Start(_context));

    /// <summary>A row read by its id a hundred times, a step for each.</summary>
    internal async Task One() => Must(await _one.Start(_context));

    /// <summary>10,000 rows put in by one step that goes over a list.</summary>
    internal async Task Loop() => Must(await _loop.Start(_context));

    private Action Do(string action, string sql, params (string Name, object? Value)[] value)
        => Make.Action(_context, "db", action, [("Sql", sql),
            .. value.Length > 0 ? [("Value", value.ToDictionary(each => each.Name, each => each.Value))] : Array.Empty<(string, object?)>(),
            .. action == "select" ? [("One", true)] : Array.Empty<(string, object?)>()]);

    private Action To(string name, string value)
        => Make.Action(_context, "variable", "set", Make.Param(_context, "Name", $"%{name}%", "variable"), ("Value", value));

    // a goal that has the step of `action` so many times
    private Task<global::app.goal.@this> Read(string name, int times, params Action[] action)
        => RealGoalLoad.ViaChannel(_context.App, Make.Goal(_context, name,
            Enumerable.Range(0, times).Select(at => Make.Step($"{name} {at}", action)).ToArray()));

    private static void Must(global::app.data.@this answer)
    {
        if (!answer.Success) throw new InvalidOperationException(answer.Error!.Message);
    }
}
