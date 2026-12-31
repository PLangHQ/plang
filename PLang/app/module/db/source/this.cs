using app.module.db.code;
using IMark = app.goal.setup.IMark;
using Goal = app.goal.@this;
using Name = app.module.db.source.name.@this;
using Path = app.type.item.path.@this;
using Run = app.goal.setup.run.@this;

namespace app.module.db.source;

/// <summary>
/// A data source of an app: its name as <c>create data source</c> writes it, the kind of its database, where that lies when
/// it is said, and the goal that sets it up. An action hands itself to it, and it hands the action on to its database, whose
/// kind it finds by name and never asks about. One whose name has a variable is as many databases as there are values, and
/// <see cref="Of"/> answers the one a step is for. It never changes; the app's own row of it is written by its tags.
/// </summary>
[global::app.Attributes.PlangType("db.source")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.module.on.IRefusing
{
    public static string Shape => "object";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>Its name, as it is written. The program's own database is <c>data</c>.</summary>
    [Out, Store] public Name Name { get; }

    /// <summary>The file its database is in, when that is said; none, and the database lies by its name in the app's
    /// stores.</summary>
    [Out, Store] public Path? Path { get; }

    /// <summary>The kind of its database.</summary>
    [Out, Store] public string Kind { get; }

    /// <summary>The name of the goal that makes its tables, as Setup's step writes it. None for the program's own, which
    /// Setup makes, and for a database somebody else made.</summary>
    [Out, Store] public string? Setup { get; }

    /// <summary>The parts of its name, each with its value.</summary>
    public IReadOnlyList<string> Part { get; }

    /// <summary>Its name with the values in it, as a person is shown it. A value somebody chose says nothing but itself: one
    /// with anything in it but letters, digits and <c>_ - . @</c> stands in quotes, and there a quote, and what can't be seen,
    /// is written by its code.</summary>
    internal string Said => string.Join('/', Part.Select((part, i) =>
        !Name.Part[i].IsVariable || part.All(each => char.IsLetterOrDigit(each) || "_-.@".Contains(each)) ? part
        : $"\"{string.Concat(part.Select(each => each is not ('"' or '\\') && (each == ' ' || char.IsLetterOrDigit(each) || char.IsPunctuation(each) || char.IsSymbol(each))
            ? each.ToString() : $"\\u{(int)each:x4}"))}\""));

    /// <summary>The app it is of.</summary>
    internal app.@this App { get; }

    /// <summary>The data source <paramref name="name"/> of <paramref name="app"/>, as Setup says it.</summary>
    internal @this(Name name, Path? path, string kind, string? setup, app.@this app) : base(app.type.list[typeof(@this)])
    {
        Name = name;
        Path = path;
        Kind = kind;
        Setup = setup;
        App = app;
        Part = [.. name.Part.Select(part => part.Key)];
    }

    // The database of `source` whose name has the values `part`.
    private @this(@this source, IReadOnlyList<string> part) : this(source.Name, source.Path, source.Kind, source.Setup, source.App)
        => (Part, _root) = (part, source.Root);

    /// <summary>The one among the app's data sources that it is of: itself, unless it was made for the values in a name. It
    /// stands for the setup goal of all of them, as long as Setup says it as it does.</summary>
    internal @this Root => _root ?? this;
    private readonly @this? _root;

    /// <summary>Its tables, as an event on one is bound to them: the <see cref="Root"/>'s, so that an actor keeps one list of
    /// events for a table, however many databases it is in.</summary>
    [global::app.LlmBuilder]
    public table.list.@this table => _root?.table ?? (_table ??= new(this, App));
    private table.list.@this? _table;

    /// <summary>The database of it that <paramref name="name"/>, a name a step says and one of its, is for: with the values it
    /// has now for <paramref name="context"/>.</summary>
    internal async ValueTask<@this> Of(Name name, actor.context.@this context)
    {
        if (!Name.Part.Any(part => part.IsVariable)) return this;
        var part = await Name.Value(name, context);
        return _last is { } last && last.Part.SequenceEqual(part) ? last : _last = new(this, part);
    }

    // the last one asked for: a program's steps come one after another to one user's
    private volatile @this? _last;

    /// <summary>The same database, as somebody else to its kind: what a setup that is running makes, on a connection of its
    /// own.</summary>
    internal @this Copy() => new(this, Part);

    /// <summary>Whether plang makes its database when it isn't there: the program's own, and one with a goal that sets it
    /// up. Any other is somebody else's.</summary>
    internal bool IsMade => Setup != null || Name.Key == list.@this.Data;

    /// <summary>Whether its database is in memory: a test's app keeps nothing on disk.</summary>
    internal bool IsMemory => App.Mode.Value == Mode.Test;

    /// <summary>The test its app runs in, whose apps share what they keep; null when there is none.</summary>
    internal global::app.test.node.@this? Test => ((global::app.origin.@this)App.actor.list.System).Test;

    /// <summary>Whether <paramref name="source"/> is the same database.</summary>
    internal bool Is(@this source)
        => ReferenceEquals(App, source.App) && Name.Key == source.Name.Key && Part.SequenceEqual(source.Part);

    /// <summary>Its database's kind; why there is none is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    internal IDatabase Database(actor.context.@this context)
        => context.App.Code.Get<IDatabase>(Kind) is var (database, error) && database != null ? database : throw new global::app.error.AppException(error!);

    // ---- its setup

    /// <summary>The steps whose work its database holds, each by its key: a list.</summary>
    internal async Task<data.@this<global::app.type.item.list.@this>> Mark(actor.context.@this context)
    {
        try { return await Database(context).Setup(this, context); }
        catch (global::app.error.AppException stopped) { return context.Error<global::app.type.item.list.@this>(stopped.Error); }
    }

    /// <summary>Whether every step of its setup goal is marked by <paramref name="mark"/>; one without a setup goal has
    /// nothing to mark.</summary>
    internal async Task<bool> IsDone(IMark mark, actor.context.@this context)
    {
        if (Setup == null) return true;
        var done = await new Run(mark, this).IsDone((await Goal()).Step);
        return done.Success ? done.ToBoolean() : throw new global::app.error.AppException(done.Error!);
    }

    /// <summary>Runs the steps of its setup goal that <paramref name="mark"/> hasn't, on the call stack of the step that came
    /// to it with <paramref name="context"/>. The variables there are the ones in its name, each its value as text, and none
    /// of the ones who asked has.</summary>
    internal async Task<data.@this> Start(IMark mark, actor.context.@this context)
    {
        var goal = await Goal();
        using var child = context.Child(context.Actor, context.CancellationToken);
        for (var i = 0; i < Part.Count; i++)
        {
            if (Name.Part[i].Variable is not { } variable) continue;
            var set = await variable.Set(Part[i], child);
            if (!set.Success) return set;
        }
        return await goal.Start(child, null, new Run(mark, this));
    }

    // Its setup goal, as seen from Setup, whose step names it.
    private async Task<Goal> Goal()
    {
        var goals = App.goal.list;
        var found = await goals.Setup.Goal();
        if (!found.Success) throw new global::app.error.AppException(found.Error!);
        var goal = await goals.Find(Setup!, await found.Value() as Goal);
        return goal.Success && await goal.Value() is { } its ? its : throw new global::app.error.AppException(goal.Error
            ?? new Error($"The setup goal {Setup} of the data source {Name} isn't there.", "GoalNotFound", 404));
    }

    // ---- itself

    public override bool IsLeaf => false;

    public override string ToString() => Name.Text;

    /// <summary>Nothing starts an event on it: one is on a table in it.</summary>
    public Error? Refused(string moment, global::app.@event.When when)
        => new($"The data source {Name} has no {moment}. An event is on a table in it: %!db.source[\"{Name}\"].table[\"orders\"].on.insert%.", "EventRefused", 400);

    /// <summary>A data source passes through, and the app's own row of one is read back; anything else is none.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this source) return source;
        var context = data.Context;
        if (raw is dict row && Name.Create(row.Get("name", context)?.Peek(), null, data) is { } name)
            return new(name, row.Get("path", context)?.Peek() is { IsNull: false } path ? path as Path ?? Path.Resolve(path.RawText ?? "", context) : null,
                row.Get("kind", context)?.Peek().RawText ?? list.@this.Sqlite, row.Get("setup", context)?.Peek().RawText, context.App);
        if (data.Error == null)
            data.Fail(new Error($"%{data.Name}% is no data source: it is made by 'create data source', or read from its own row.", "CreateItemDeclined", 400));
        return null;
    }
}
