using app.module.db.code;
using Action = app.goal.step.action.@this;
using Frame = app.call.@this;
using Name = app.module.db.source.name.@this;
using Path = app.type.item.path.@this;
using Property = app.type.item.property.list.@this;
using Run = app.goal.setup.run.@this;
using Sets = app.module.db.source.set.list.@this;

namespace app.module.db.source.list;

// inside, since the actions db.source and db.set have these names one namespace out
using Event = app.module.db.@event.@this;
using Set = app.module.db.source.set.@this;
using Source = app.module.db.source.@this;
using Table = app.module.db.schema.table.@this;

/// <summary>
/// The data sources of an app: the program's own, <c>data</c>, and each that a step of Setup made, kept in the app's store.
/// The first who asks for one that isn't <c>data</c> loads them, so a program that names none never reads them. It answers
/// which one a step uses: the one it says, else the nearest that is set on its call stack, else <c>data</c>. What a build
/// knows of them is a list of its own (<see cref="Build"/>). A program reaches them at <c>%!db.source%</c>, and one of them
/// by its name there: <c>%!db.source["shop"]%</c>.
/// </summary>
public class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.module.on.IRefusing
{
    public static string Shape => "object";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>The name of the program's own data source.</summary>
    internal const string Data = "data";

    /// <summary>The kind of database a data source has when none is said.</summary>
    internal const string Sqlite = "sqlite";

    // where the store keeps them
    private const string Address = "db.source";

    private protected readonly app.@this _app;
    private readonly SemaphoreSlim _gate = new(1, 1);
    // each looks for a table on its own: what the others are made of is worked out by one at a time
    private readonly SemaphoreSlim _fit = new(1, 1);
    // the ones Setup made, once they are loaded
    private volatile IReadOnlyList<Source>? _all;

    /// <summary>The data sources of <paramref name="app"/>.</summary>
    internal @this(app.@this app) : base(app.type.list[typeof(@this)])
    {
        _app = app;
        data = new(new Name(Data, app.type.list), null, Sqlite, null, app);
    }

    // ---- as a program reaches them

    /// <summary>A name in brackets is a data source's, as Setup writes it. Another is an error that says those there are.</summary>
    public override async ValueTask<data.@this> Get(data.@this parent, string key, bool isIndex)
    {
        var context = parent.Context;
        try
        {
            var name = new Name(key, _app.type.list);
            var source = await (await Held(context)).Find(name);
            return source.Name.Key == name.Key ? new data.@this(key, source, parent: parent)
                : context.Error(new Error($"There is no data source {name} by itself: it is one of {source}, and is reached by that name.", "DataSourceNotFound", 404));
        }
        catch (global::app.error.AppException missing) { return context.Error(missing.Error); }
    }

    /// <summary>So is one after a dot, but <c>on</c>.</summary>
    public override async ValueTask<data.@this> Get(data.@this parent, string key) => await On(parent, key) ?? await Get(parent, key, true);

    /// <summary>Nothing starts an event on them. The action that makes one has their name, and is reached with brackets.</summary>
    public Error? Refused(string moment, global::app.@event.When when)
        => new($"The data sources have no {moment}. The action 'create data source' has: %!db[\"source\"].on.{moment}%.", "EventRefused", 400);

    /// <summary>Those that hold for the run of <paramref name="context"/>: a step that is being built has what the build
    /// knows.</summary>
    internal async ValueTask<@this> Held(actor.context.@this context) => context.call.Step is { } step && await Build(step) is { } build ? build : this;

    public override bool IsLeaf => false;

    /// <summary>They are the app's own, so whoever copies what holds them has the same.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => Address;

    /// <summary>The module <c>db</c> has them; nothing else is made into them.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this sources) return sources;
        if (raw is global::app.module.@this) return data.Context.App.goal.list.Setup.source;
        data.Fail(new Error($"%{data.Name}% is not the data sources of the program: those are %!db.source%.", "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>The program's own.</summary>
    internal Source data { get; }

    /// <summary>The data sources as the build that is running knows them, for the goal of <paramref name="action"/>; null when
    /// none is.</summary>
    internal ValueTask<build.@this?> Build(Action action) => action.Step is { } step ? Build(step) : default;

    /// <summary>The same, for <paramref name="step"/>.</summary>
    internal async ValueTask<build.@this?> Build(Step step)
        => _app.build is { Enabled.Value: true } build && step.Goal is { } goal ? await build.Setup.Source(goal, _app) : null;

    /// <summary>Those Setup made. A row that can't be read is thrown, and the next who asks reads again.</summary>
    private protected virtual async ValueTask<IReadOnlyList<Source>> All()
    {
        if (_all is { } all) return all;
        await _gate.WaitAsync();
        try { return _all ??= await Read(); }
        finally { _gate.Release(); }
    }

    private async Task<IReadOnlyList<Source>> Read()
    {
        var context = _app.actor.list.System.Context;
        var rows = await _app.store.GetAll<Source>(Address);
        if (!rows.Success) throw new global::app.error.AppException(rows.Error!);
        var all = new List<Source>();
        foreach (var row in (await rows.Value())!.Items(context))
        {
            var source = await row.Value<Source>();
            all.Add(row.Success && source != null ? source : throw new global::app.error.AppException(row.Error
                ?? new Error($"The app's row of the data source '{row.Name}' can't be read.", "DataSourceUnread", 500)));
        }
        return all;
    }

    /// <summary>
    /// Keeps the data source <paramref name="action"/> says, a step of Setup's own, in the place of the one with the same
    /// written parts. Nothing of its database is made: the first who writes to it does that.
    /// </summary>
    internal async Task<data.@this> Add(db.Source action)
    {
        var context = action.Context;
        if (context.call.Scope?.GetItem<Run>() is not { Source.Setup: null }) return context.Error(action.Outside);
        try
        {
            var source = await Said(action);
            if (source.Setup != null)
            {
                var goal = await action.Action.Pick(context, _app.goal.list, action.Action.Step?.Goal);
                if (!goal.Success || goal.Exits) return goal;
            }
            var looked = await source.Database(context).Look(source, context);
            return !looked.Success || looked.Exits ? looked : await Add(source, context);
        }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }
    }

    /// <summary>The data source <paramref name="action"/> says, as its step writes it. Why it can't be one is thrown.</summary>
    private protected async Task<Source> Said(db.Source action)
    {
        var name = Written(action.Name);
        if (name.Key is Data or "main" or "temp")
            throw Refused($"The name {name} is taken: {(name.Key == Data ? "it is the program's own database" : "SQLite has a meaning for it")}.");
        var variable = name.Part.Where(part => part.IsVariable).Select(part => part.Text.ToLowerInvariant()).ToList();
        if (variable.Count != variable.Distinct().Count()) throw Refused($"The name {name} has one variable twice.");
        if (action.Path is { HasVariable: true })
            throw Refused($"The path of the data source {name} holds a variable. One path is one database: write it out, or leave it out and the database lies by its name.");
        if (action.Setup is { HasVariable: true }) throw Refused($"The setup goal of the data source {name} is written out, never a variable.");

        var kind = (await action.Kind.Value())?.RawText;
        if (action.Kind.Error is { } unread) throw new global::app.error.AppException(unread);
        var setup = action.Setup is { IsInitialized: true } ? action.Action[nameof(db.Source.Setup)]!.Value!.RawText : null;
        Path? path = null;
        if (action.Path is { IsInitialized: true } said)
        {
            path = await said.Value();
            if (said.Error is { } lost) throw new global::app.error.AppException(lost);
            // written from the app's root, and in small letters: what a disk calls one file is one on every disk
            path = path is { IsNull: false } ? Path.Resolve(path.Relative(action.Context).Raw.ToLowerInvariant(), _app.actor.list.System.Context) : null;
        }
        if (path != null && variable.Count > 0)
            throw Refused($"The data source {name} has a database for each value of {string.Join(" and ", variable)}, and a path is one file, which they would all be in. "
                + "Leave the path out, and each lies by its name.");
        var source = new Source(name, path, kind ?? Sqlite, setup, _app);
        return source.Database(action.Context).Refused(source) is { } refused ? throw new global::app.error.AppException(refused) : source;

        global::app.error.AppException Refused(string why) => new(new Error(why, "DataSourceNameRefused", 400));
    }

    /// <summary>Why <paramref name="source"/> can't be beside <paramref name="other"/>, another data source: some name could be
    /// both's, or one file is, and they would be two with one database. Null when it can.</summary>
    private protected Error? Twice(Source source, Source other)
        => other.Name.Text.Equals(source.Name.Text, StringComparison.OrdinalIgnoreCase)
            ? new Error($"The data source {source} is made twice: one step makes it. For another one, write another name.", "DataSourceTwice", 400)
            : other.Name.Meets(source.Name)
            ? new Error($"The data sources {other} and {source} would have one database for some names: give one of them another written part.", "DataSourceTwice", 400)
            : source.Path != null && source.Path.Equals(other.Path)
                ? new Error($"The data sources {other} and {source} are both in {source.Path}: a database has one name.", "DataSourceTwice", 400) : null;

    // Keeps `source`, in the place of the one with its written parts.
    private async Task<data.@this> Add(Source source, actor.context.@this context)
    {
        var key = source.Name.Key;
        foreach (var each in (await All()).Prepend(data))
            if (each.Name.Key != key && Twice(source, each) is { } twice) return context.Error(twice);
        await _gate.WaitAsync();
        try
        {
            var kept = await _app.store.Set(Address, key, new data.@this(key, source, context: _app.actor.list.System.Context));
            if (!kept.Success) return kept;
            _all = [.. _all!.Where(each => each.Name.Key != key), source];
        }
        finally { _gate.Release(); }
        return context.Ok();
    }

    // The data source whose name `name`, a step's, is one of; what there is instead is thrown.
    private async ValueTask<Source> Find(Name name) => data.Name.Has(name) ? data : Find(name, await All());

    /// <summary>The one of <paramref name="all"/> and <c>data</c> whose name <paramref name="name"/>, a step's, is one of; what
    /// there is instead is thrown.</summary>
    private protected virtual Source Find(Name name, IReadOnlyList<Source> all)
        => all.Prepend(data).FirstOrDefault(each => each.Name.Has(name)) ?? throw new global::app.error.AppException(new Error(
            $"There is no data source {name}: the app's are {string.Join(", ", all.Prepend(data))}. 'create data source', in Setup, makes one.",
            "DataSourceNotFound", 404));

    // The database `name`, a step's, says, with the values it has for `context`.
    private async ValueTask<Source> Named(Name name, actor.context.@this context)
        => Running(await (await Find(name)).Of(name, context), context);

    /// <summary>The name <paramref name="property"/> holds, as the step writes it: nothing in it is opened.</summary>
    private protected Name Written(data.@this<Name> property)
        => property.Peek() as Name ?? new Name(property.Peek().RawText ?? property.Peek().Variable.FirstOrDefault()?.Text ?? "", _app.type.list);

    // ---- which one a step says

    // The data source `name` says as `action` runs, which lies from then on the action's frame and its step's: the events of
    // them are on the one that was written in, whatever is in the name's variables later. Nobody but the action lays it. A
    // loop's item has frames of its own, and what is said there goes no further.
    private async ValueTask<Source> Of(Action action, data.@this<Name> name, actor.context.@this context)
    {
        Source? source = null;
        try { return source = await Named(Written(name), context); }
        finally { Lay(source, action, context); }
    }

    // Lays `source` on the frame of `action` and on its step's. With none, there is nothing there after: what an earlier try
    // laid is taken away.
    private void Lay(Source? source, Action action, actor.context.@this context)
    {
        for (var frame = context.call.Current; frame != null && !Holds(frame); frame = frame.Caller)
        {
            var isStep = frame.Action == null && frame.Step != null;
            var isIts = isStep || ReferenceEquals(frame.Action, action);
            if (isIts && source != null) frame.SetItem(source);
            // a frame has no other way to be rid of an item; it answers null for it then, as for one it never had
            else if (isIts && frame.GetItem<Source>() != null) frame.SetItem<Source>(null!);
            if (isStep) return;
        }
    }

    /// <summary>The parts of the name of the data source that <paramref name="action"/> is on if it runs now for
    /// <paramref name="context"/>, each with its value: the one it says, by its step or its setting, else the one that holds
    /// where it stands. Why its name can't be told is thrown, as when the action runs.</summary>
    internal async ValueTask<IReadOnlyList<string>> Part(Action action, actor.context.@this context)
    {
        if (!IsSql(action)) return (await Of(context)).Part;
        var name = (action.Seed as ISql)?.Source is { IsInitialized: true } seed ? seed
            : action[nameof(ISql.Source)]?.Data(context) is { HasValue: true } said ? said.As<Name>()
            : await context.Setting.Get(action, "source") is { IsInitialized: true } setting ? setting.As<Name>() : null;
        return (name != null ? await Named(Written(name), context) : await Of(context)).Part;
    }

    // The data source of the action or the step that the event running in `running` came of; null when that says none. It is the
    // one it was on, and before it has run, the one its name says now, for the event alone: the action asks for itself. A
    // name that says none yet is the action's to refuse, so then too it is null.
    private async ValueTask<Source?> Event(Frame running, actor.context.@this context)
    {
        // a retry is in the frame of the first try, so what lies there before an action is an earlier try's
        var isBefore = running.Event!.Peek() is global::app.@event.@this { Name: "start" } @event && @event.When.Value == global::app.@event.When.before;
        for (var frame = running.Caller; frame != null && !Holds(frame); frame = frame.Caller)
        {
            var action = frame.Action;
            if (action != null && !IsSql(action)) continue;
            if (!(isBefore && action != null) && frame.GetItem<Source>() is { } source) return Running(source, context);
            action ??= frame.Step is { } step ? Says(step) : null;
            if (action?[nameof(ISql.Source)] is not { } said) return null;
            var name = Written(said.Data(context).As<Name>());
            var named = await Find(name);
            try { return Running(await named.Of(name, context), context); }
            catch (global::app.error.AppException) { return null; }
        }
        return null;
    }

    // The action that says the data source of `step`: the last that says one. What a loop there runs is on one for each item,
    // so the step isn't on it.
    private Action? Says(Step step)
    {
        var code = step.Code.Items();
        return code.LastOrDefault(action => IsSql(action) && action[nameof(ISql.Source)] != null
            && !code.Any(each => each.Body?.Items().Contains(action) == true));
    }

    /// <summary>Whether <paramref name="action"/> hands SQL to a data source.</summary>
    private protected bool IsSql(Action action) => typeof(ISql).IsAssignableFrom(action.Module.Handler(action.Name));

    // ---- which one a step uses

    /// <summary>
    /// The one that holds where <paramref name="context"/>'s run is: from its frame outward, the nearest that is set, a setup's
    /// that runs there, or the one of the step that an event came of. None on the way, or the way leads to another actor's
    /// run, and it is <c>data</c>.
    /// </summary>
    private async ValueTask<Source> Of(actor.context.@this context)
    {
        var at = context;
        // the frame a place is counted from: the one the way came through last that sets lie on
        var inner = context.call.Current;
        for (var frame = inner; frame != null; frame = frame.Caller)
        {
            while (!frame.Of(at.call))
                if (at.Parent is not { } parent || parent.Actor != context.Actor) return data;
                else at = parent;

            if (Holds(frame))
            {
                if (await Kept(frame) is { } sets && sets.At(Place(inner!, frame)) is { } set)
                    // one that came back from a saved run, or that a program wrote, is found by its parts, judged as a step's are
                    return set.Source is { } source ? Running(source, context) : await Named(new Name(set.Part, _app.type.list), context);
                inner = frame;
            }
            if (frame.GetItem<Run>() is { } run) return run.Source;
            if (frame.Event != null && await Event(frame, context) is { } its) return its;
        }
        return data;
    }

    // Whether sets lie on `frame`: a goal's, and one that binds names of its own, a loop's item among them.
    private bool Holds(Frame frame) => frame.IsGoal || !frame.Deepens;

    // What was set on `frame`; null when nothing was. A frame with no properties is given none by being asked.
    private ValueTask<Sets?> Kept(Frame frame)
    {
        if (frame.GetItem<Property>()?[Sets.Key] is not { } kept) return default;
        return kept.Peek() is Sets sets ? new(sets) : Read(kept.As<Sets>());

        async ValueTask<Sets?> Read(data.@this<Sets> read)
        {
            return await read.Value() ?? throw new global::app.error.AppException(read.Error
                ?? new Error($"What the call keeps as {Sets.Key} isn't what 'set data source' leaves there.", "DataSourceSetRefused", 400));
        }
    }

    // Where the way from `inner` out to `outer` leaves it: the step it is in and the action, and so on inward, by their places.
    private List<int> Place(Frame inner, Frame outer)
    {
        var place = new List<int>();
        for (var frame = inner; frame != null && !ReferenceEquals(frame, outer); frame = frame.Caller)
            if (Holds(frame) || frame is global::app.call.clause.@this) continue;
            else if (frame.Action is { } action) place.Add(action.Index ?? 0);
            else if (frame.Step is { } step) place.Add(step.Index);
        place.Reverse();
        return place;
    }

    /// <summary>Whether the data source <paramref name="step"/> says is the same one whenever it is asked: its name has no
    /// variable in it. So is one that says none.</summary>
    internal bool IsFixed(Step step, actor.context.@this context)
        => Says(step)?[nameof(ISql.Source)] is not { } name || !Written(name.Data(context).As<Name>()).Part.Any(part => part.IsVariable);

    /// <summary>Whether <paramref name="step"/>, of Setup, which <paramref name="key"/> names, is marked in the database of the
    /// data source it says. One that says none, or one that can't be told before the step runs, has no mark there.</summary>
    internal async Task<data.@this> IsMarked(Step step, string key, actor.context.@this context)
    {
        if (Says(step)?[nameof(ISql.Source)] is not { } name) return context.Ok(false);
        try
        {
            var marks = await (await Named(Written(name.Data(context).As<Name>()), context)).Mark(context);
            if (!marks.Success) return marks;
            foreach (var each in (await marks.Value())!.Items(context))
                if (await each.Peek().Letters(context) == key) return context.Ok(true);
            return context.Ok(false);
        }
        catch (global::app.error.AppException) { return context.Ok(false); }
    }

    // `source` as a setup of it has it that is running and that this step is under, whoever's actor it came to: that one has the
    // connection. Itself when none is.
    private Source Running(Source source, actor.context.@this context)
        => source.Setup == null ? source : Run(context, source)?.Source ?? source;

    // The nearest setup that the run of `context` is under, of `source` when it is said; null when there is none.
    private Run? Run(actor.context.@this context, Source? source = null)
    {
        for (var at = context; at != null; at = at.Parent)
            for (var frame = at.call.Current; frame != null; frame = frame.Caller)
                if (frame.GetItem<Run>() is { } run && (source == null || run.Source.Is(source))) return run;
        return null;
    }

    /// <summary>
    /// Sets the data source <paramref name="action"/> says, with the values its name has now, where the step is: on the nearest
    /// frame outward that is a goal's or has names of its own, and there it holds from its step on. No step of a setup sets
    /// one, since a step there is known by its words, and they would be the same on another database.
    /// </summary>
    internal async Task<data.@this> Set(db.Set action)
    {
        var context = action.Context;
        if (context.call.Scope?.GetItem<Run>() != null) return context.Error(action.InSetup(Written(action.Name)));
        try
        {
            var name = Written(action.Name);
            var source = await (await Find(name)).Of(name, context);
            var inner = context.call.Current!;
            var frame = inner;
            while (!Holds(frame) && frame.Caller is { } caller) frame = caller;
            var sets = await Kept(frame) ?? new Sets([], _app.type.list[typeof(Sets)]);
            frame.property.Add(Sets.Key, new data.@this(Sets.Key, sets.Add(new Set(source.Part, Place(inner, frame), source)), context: context));
            return context.Ok();
        }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }
    }

    /// <summary>
    /// Deletes the database <paramref name="action"/> says, with the values its name has now, once the actor whose step it is has
    /// said yes: no variable and no event answers for them. Only one plang makes again is deleted, so neither the program's own nor
    /// somebody else's, and no step of a setup deletes one, whatever goal it is in. The data source stays.
    /// </summary>
    internal async Task<data.@this> Remove(db.Remove action)
    {
        var context = action.Context;
        try
        {
            var name = Written(action.Name);
            if (Run(context) != null) return context.Error(action.InSetup(name));
            var source = await (await Find(name)).Of(name, context);
            if (action.Refused(source) is { } refused) return context.Error(refused);
            var database = source.Database(context);
            if (!await database.IsThere(source, context))
                return context.Error(new Error($"There is no database {source.Said} to delete.", "DatabaseMissing", 404));

            var answer = await context.Actor.Permission.Ask(new(
                $"Delete the database {source.Said} and everything in it? It can't be brought back. (y/n)", _app.type.list[typeof(global::app.type.item.text.@this)]), context);
            // asked just as the question is of what the input gave it: whatever that was handed on for is no yes
            return !answer.Success || answer.ShouldExit() ? answer : await database.Remove(source, context);
        }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
    }

    // ---- a table by its name

    /// <summary>The tables by the name <paramref name="name"/> in <paramref name="only"/>, or with none said in the databases of the
    /// program, one for each that has it, as their setup goals make them; none when they may have it and nobody here knows. When
    /// it is known that none has it, that is thrown, with the ones there are.</summary>
    internal async Task<IReadOnlyList<Table>> Table(string name, Source? only, actor.context.@this context)
    {
        var table = new List<Table>();
        var isKnown = true;
        await _fit.WaitAsync(context.CancellationToken);
        try
        {
            foreach (var source in only != null ? [only] : (await All()).Prepend(data))
                if (await Table(source, context) is { } its) table.AddRange(its);
                else isKnown = false;
        }
        finally { _fit.Release(); }
        var found = table.FindAll(each => string.Equals(each.Name, name, StringComparison.OrdinalIgnoreCase));
        return found.Count > 0 || !isKnown ? found : throw new global::app.error.AppException(new Error($"There is no table {name}{(only == null ? "" : $" in {only}")}: "
            + (table.Count == 0 ? "there is none yet." : $"the tables are {string.Join(", ", table.Select(each => each.Name).Distinct(StringComparer.OrdinalIgnoreCase))}."),
            "TableNotFound", 404));
    }

    /// <summary>The tables of <paramref name="source"/>, as its setup goal makes them; null when they aren't known.</summary>
    private protected virtual async Task<IReadOnlyList<Table>?> Table(Source source, actor.context.@this context)
        => await source.Schema(context) is { } schema ? await schema.Table(context) : null;

    // ---- an action

    /// <summary>What <paramref name="work"/> answers for <paramref name="action"/> with the data source it uses and that one's
    /// database. SQL with a variable in it goes to none. The events on tables the step starts are handed along, null when there
    /// are none, and what is after them runs once the database is done with the step.</summary>
    internal async Task<data.@this> Do<T>(T action, Func<IDatabase, T, Source, Event?, Task<data.@this>> work) where T : ISql
    {
        var context = action.Context;
        if (action.Sql.HasVariable) return context.Error(action.Variable);
        try
        {
            var source = action.Source is { IsInitialized: true } name ? await Of(action.Action, name, context) : await Of(context);
            var run = context.call.Scope?.GetItem<Run>();
            // what a database is made of is changed by the steps that set it up alone, and those change no other
            if (action is ISetup making && !ReferenceEquals(run?.Source, source)) return context.Error(making.Outside);
            if (run is { Source.Setup: not null } && !ReferenceEquals(run.Source, source))
                return context.Error(action.Beside(run.Source, source.Name));
            var @event = await IsHeard(source, context) ? new Event(action, source) : null;
            var answer = await work(source.Database(context), action, source, @event);
            if (answer.Error is { Key: "SqlInvalid" } unfit && action is not ISetup) answer = context.Error(await Elsewhere(action, source, unfit));
            return @event == null ? answer : await @event.After(answer);
        }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
    }

    // Whether an event of the actor is on a table that `source` may have. Every step on a database asks, so with none it makes
    // nothing. What a setup of `source` does is no step of the program's, and nobody hears it.
    private async ValueTask<bool> IsHeard(Source source, actor.context.@this context)
    {
        var events = context.Actor!.@event;
        await events.Loaded(context.CancellationToken);
        return events.Items().Any(source.table.IsBound) && Run(context, source) == null;
    }

    // `unfit`, why the SQL of `action` doesn't fit the database of `source`, with the data sources it fits, when there are any:
    // it is looked at on what the setup goal of each makes, and no program's database is opened for it.
    private async Task<Error> Elsewhere(ISql action, Source source, Error unfit)
    {
        var context = action.Context;
        var fit = new List<Source>();
        await _fit.WaitAsync(context.CancellationToken);
        try
        {
            foreach (var each in (await All()).Prepend(data))
                if (each.Name.Key != source.Name.Key && await each.Fits(action)) fit.Add(each);
        }
        // what one of the others is made of can't be said, so nothing more is said of the step
        catch (global::app.error.AppException) { return unfit; }
        finally { _fit.Release(); }
        return fit.Count == 0 ? unfit : Elsewhere(source, fit, unfit);
    }

    /// <summary>Why SQL that doesn't fit <paramref name="source"/>, as <paramref name="unfit"/> says, stops the step, when it fits
    /// <paramref name="fit"/>.</summary>
    private protected Error Elsewhere(Source source, IReadOnlyList<Source> fit, Error unfit)
        => new($"The SQL doesn't fit the data source {source}, which the step is on. It fits {string.Join(" and ", fit)}: "
            + $"say it in the step, in data source {fit[0]}.", "DataSourceUnfit", unfit.Status) { list = [unfit] };
}
