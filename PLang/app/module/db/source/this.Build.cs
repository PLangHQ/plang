using System.Text.RegularExpressions;
using app.module.db.code;
using Action = app.goal.step.action.@this;
using Goal = app.goal.@this;

namespace app.module.db.source;

// What a build asks: does a step fit the tables its Setup makes, and which of them does it touch. Outside a build nothing
// here answers anything.
public sealed partial class @this
{
    // where the .pr says what a step touches: a property of the action's Sql
    private const string Touches = "table";

    /// <summary>Why <paramref name="action"/> can't be a step's as it stands: its SQL doesn't fit the tables, or, for a step
    /// built before, it touches something else now than its <c>.pr</c> says. Null when it can, and outside a build.</summary>
    internal async Task<Error?> Validate(ISql action)
    {
        if (await Touch(action) is not { } touch) return null;
        if (touch.Error is { } error) return error;
        if (!touch.IsKnown)
            return new Error($"The {Kind} database can't say what this SQL does, so a build doesn't take it.", "SqlUnknown", 400);
        if (action.Action.Property[nameof(ISql.Sql)]?.Properties[Touches] is not { } written) return null;
        var context = action.Context;
        return await touch.Written(context).Compare(global::app.type.item.@this.Create(written, context), context) == data.Comparison.Equal ? null
            : new Error("The step touches other tables or columns now than when it was built.", "TouchChanged", 409);
    }

    /// <summary>Writes what <paramref name="action"/> touches with its SQL, and warns of what may be a mistake in it.</summary>
    internal async Task<data.@this?> Build(ISql action)
    {
        if (await Touch(action) is not { Error: null, IsKnown: true } touch) return null;
        await foreach (var warning in Warning(action, touch)) await action.Action.Warn(warning, action.Context);
        if (touch.Table is { Count: > 0 }) action.Action.Property[nameof(ISql.Sql)]!.Properties[Touches] = touch.Written(action.Context);
        return null;
    }

    /// <summary>Whether the SQL of <paramref name="action"/> can be run on what its setup goal makes, as a build looks at it; a
    /// database somebody else made says nothing of itself.</summary>
    internal async Task<bool> Fits(ISql action)
    {
        var context = action.Context;
        var goal = Setup != null ? await Goal() : (await App.goal.list.Setup.Goal()).Peek() as Goal;
        return goal != null && IsMade
            && await (await Database(context).Schema(goal, Changes(goal.Step.Items()), context)).Touch(action) is { Error: null, IsKnown: true };
    }

    /// <summary>The tables of the database <paramref name="goal"/> uses, for who writes its steps: each its name and its
    /// columns, with their types. Empty when no step of it is to use the database, or its Setup can't be read yet.</summary>
    internal async Task<data.@this> Table(Goal goal, actor.context.@this context)
    {
        var all = new global::app.type.item.list.@this(new List<object?>(), context.App.type.list["list"]);
        if (!goal.Step.Items().Any(step => step.Pick.Listed.Any(listed => listed.Name.StartsWith("db.", StringComparison.Ordinal)))) return context.Ok(all);
        var found = await context.App.build!.Setup.Of(goal, context);
        if (!found.Success || await found.Value() is not Goal setup) return context.Ok(all);
        var (database, error) = context.App.Code.Get<IDatabase>(Kind);
        if (database == null) return context.Error(error!);

        var dict = context.App.type.list["dict"];
        foreach (var table in await (await database.Schema(setup, Changes(setup.Step.Items()), context)).Table(context))
            if (IsShown(table.Name))
                all = all.Add(new dict(dict).Set("name", table.Name).Set("column", table.Column.Where(column => IsShown(column.Name)).Aggregate(
                    new global::app.type.item.list.@this(new List<object?>(), context.App.type.list["list"]),
                    (columns, column) => columns.Add(new dict(dict).Set("name", column.Name).Set("type", IsShown(column.Type) ? column.Type : "")))));
        return context.Ok(all);
    }

    // Whether `name` is shown in a message: one on one line, and no longer than a name is.
    private bool IsShown(string name) => name.Length <= 64 && !name.Any(char.IsControl);

    // What `action` touches on the tables the steps of Setup make: all of them for a goal's step, and for one of Setup's own
    // the ones before it. Null outside a build.
    private async Task<touch.@this?> Touch(ISql action)
    {
        var context = action.Context;
        if (context.App.build is not { Enabled.Value: true } build || action.Action is not { Step.Goal: { } goal }) return null;
        if (action.Sql.HasVariable) return new() { Error = action.Variable };
        var found = await build.Setup.Of(goal, context);
        var setup = found.Success ? await found.Value() as Goal : null;
        // a step that is built already is one of the goal its .pr holds, so where it stands is asked of the Setup itself
        var isSetup = setup != null && goal.Parent == null && setup.Path!.Equals(goal.Path);
        var steps = setup?.Step.Items().ToList() ?? [];
        var at = isSetup ? steps.FindIndex(step => step.Code.Every.Any(each => ReferenceEquals(each, action.Action))) : -1;
        if (action is ISetup making && !(at >= 0 && Always(steps[at]).Contains(action.Action))) return new() { Error = making.Outside };
        if (setup == null) return new() { Error = found.Error };

        if (at >= 0) steps = steps[..at];
        var (database, error) = context.App.Code.Get<IDatabase>(Kind);
        if (database == null) return new() { Error = error };
        var touch = await (await database.Schema(setup, Changes(steps), context)).Touch(action);

        // what isn't there may be what a step with no code yet makes
        if (touch.Error is not { Key: "SqlInvalid" } unfit || steps.Find(step => step.Code.Count == 0) is not { } open) return touch;
        var words = $"Step {open.Index} (\"{open.Text}\") of {setup.Path} has no code yet, and may make what is missing";
        return new() { Error = at >= 0 ? new Error($"{unfit.Message} {words}.", unfit.Key, unfit.Status)
            : new Error($"{words}: Setup isn't built. Fix that step and build again.", "SetupNotBuilt", 400) };
    }

    // The actions of `steps` that change what the database is made of, in their order.
    private List<Action> Changes(IEnumerable<Step> steps)
        => [.. steps.SelectMany(Always).Where(action => typeof(ISetup).IsAssignableFrom(action.Module.Handler(action.Name)))];

    // The actions `step` runs each time it runs: none of a step that stands under another, which may not run.
    private IEnumerable<Action> Always(Step step) => step.Line.Indent > 0 ? [] : step.Code.Items();

    // What may be a mistake in `action`, and may be right: said, and the step is built.
    private async IAsyncEnumerable<Error> Warning(ISql action, touch.@this touch)
    {
        var step = action.Action.Step!;
        if (touch.Table == null)
        {
            yield return new Error($"The {Kind} database can't say which columns the SQL touches, so the .pr doesn't either.", "ColumnsUnknown", 400);
            yield break;
        }
        foreach (var text in touch.Text)
            if (text.Any(char.IsLetter) && !step.Text.Contains(text, StringComparison.OrdinalIgnoreCase))
                yield return new Error($"The SQL has the text '{text}', which the step doesn't say.", "TextNotSaid", 400);

        // a step written in formal says its columns in the SQL alone
        if (step.IsFormal) yield break;
        var word = new HashSet<string>(Words(step.Text), StringComparer.OrdinalIgnoreCase);
        if (action is IRow { Row.IsInitialized: true, Field: var field })
        {
            var name = field is { IsInitialized: true, HasVariable: false } && await field.Value() is { } fields
                ? fields.Entries(action.Context).SelectMany(entry => new[] { entry.Name, entry.Peek().RawText ?? "" }).ToList() : [];
            if (field is not { HasVariable: true } && !name.Any(word.Contains))
                yield return new Error("The step gives rows and names no column of them, so what is written is a guess. Say each: only name, email.", "ColumnNotSaid", 400);
        }
        if (touch.Table.Any(table => table.IsWhole)) yield break;
        foreach (var table in touch.Table)
            foreach (var column in table.Table.Column)
                if (word.Contains(column.Name) && !touch.Table.Any(each => each.Has(column.Name) || string.Equals(each.Table.Name, column.Name, StringComparison.OrdinalIgnoreCase)))
                    yield return new Error($"The step says {column.Name}, a column of {table.Table.Name}, and the SQL doesn't name it.", "ColumnNotUsed", 400);
    }

    // The words of `text`, a step's, but for its variables and what stands in quotes.
    private IEnumerable<string> Words(string text)
    {
        foreach (var variable in new global::app.type.item.variable.parser.@this(text, App.type.list).Variable) text = text.Replace(variable.Text, " ");
        return Regex.Matches(Regex.Replace(text, "\"[^\"]*\"", " "), @"\w+").Select(word => word.Value);
    }
}
