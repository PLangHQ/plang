using System.Text.RegularExpressions;
using app.module.db.code;
using Action = app.goal.step.action.@this;
using Goal = app.goal.@this;
using Name = app.module.db.source.name.@this;
using Setups = app.module.build.setup.@this;
using Variable = app.type.item.variable.@this;

namespace app.module.db.source.list.build;

using Source = app.module.db.source.@this;
using Table = app.module.db.schema.table.@this;
using Touch = app.module.db.touch.@this;

/// <summary>
/// The data sources of an app as the build that is running knows them: <c>data</c>, and what each <c>create data source</c>
/// among the steps of one Setup says as those stand now. It is asked what an app's own is asked and refuses the same, and the
/// app's store is neither read nor written. Each data source has its database in memory, made by the steps that set it up, so
/// no file is opened, and what a step does is checked there: on the one it says, else on the one set for it, else on any it
/// may be on when it runs.
/// </summary>
internal sealed class @this : list.@this
{
    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public new static bool Internal => true;

    // where the .pr says what a step touches: a property of the action's Sql
    private const string Touches = "table";

    private readonly Setups _build;
    // the Setup whose steps make them, and why there is none
    private readonly Goal? _setup;
    private readonly Error? _missing;
    // the actions of Setup that say them, and what those came to
    private IReadOnlyList<Action> _said = [];
    private IReadOnlyList<(Action Action, Source Source)> _made = [];
    // the setup goals, by the names Setup's steps have for them
    private readonly Dictionary<string, Goal> _goal = new(StringComparer.OrdinalIgnoreCase);
    // the actions of saved steps that are warned of
    private readonly HashSet<Action> _warned = new(ReferenceEqualityComparer.Instance);

    /// <summary>The data sources of <paramref name="app"/> that <paramref name="setup"/>, as <paramref name="build"/> has it,
    /// makes; with none, <paramref name="missing"/> is why.</summary>
    internal @this(app.@this app, Setups build, Goal? setup, Error? missing) : base(app)
    {
        _build = build;
        _setup = setup;
        _missing = missing;
    }

    // ---- which there are

    private protected override async ValueTask<IReadOnlyList<Source>> All() => [.. (await Made()).Select(each => each.Source)];

    // Those Setup's steps say, each with the action that says it. One that is refused isn't among them: why is said where that
    // step itself is asked about.
    private async ValueTask<IReadOnlyList<(Action Action, Source Source)>> Made()
    {
        if (_setup == null) return _made;
        var said = _setup.Step.Items().SelectMany(step => step.Always).Where(action => action.Module.Handler(action.Name) == typeof(db.Source)).ToList();
        if (said.SequenceEqual(_said, ReferenceEqualityComparer.Instance)) return _made;
        var made = new List<(Action Action, Source Source)>();
        foreach (var action in said)
            try
            {
                if ((await action.Bind(_app.actor.list.System.Context)).Handler is not db.Source handler) continue;
                var source = await Said(handler);
                if (made.Select(each => each.Source).Prepend(data).All(each => Twice(source, each) == null)) made.Add((action, source));
            }
            catch (global::app.error.AppException) { }
        _said = said;
        return _made = made;
    }

    // Those `action`, of `goal`, may be on: for a step of Setup the ones that are made before it.
    private async ValueTask<IReadOnlyList<Source>> Before(Action action, Goal goal)
    {
        var made = await Made();
        if (!Is(goal, _setup)) return [.. made.Select(each => each.Source)];
        var every = goal.Step.Items().SelectMany(step => step.Code.Every).ToList();
        var at = every.FindIndex(each => ReferenceEquals(each, action));
        return [.. made.Where(each => every.FindIndex(one => ReferenceEquals(one, each.Action)) < at).Select(each => each.Source)];
    }

    // The one `name`, that `action` of `goal` says, is one of. What there is instead is thrown.
    private async ValueTask<Source> Find(Name name, Action action, Goal goal) => Find(name, await Before(action, goal));

    private protected override Source Find(Name name, IReadOnlyList<Source> all)
    {
        if (data.Name.Has(name)) return data;
        if (_missing != null) throw new global::app.error.AppException(_missing);
        try { return base.Find(name, all); }
        catch (global::app.error.AppException unknown) when (_setup!.Step.Items().FirstOrDefault(step => step.Code.Count == 0) is { } open)
        {
            throw new global::app.error.AppException(new Error($"{unknown.Error.Message} {Open(open, _setup)}.", unknown.Error.Key, unknown.Error.Status));
        }
    }

    private string Open(Step step, Goal goal) => $"Step {step.Index} (\"{step.Text}\") of {goal.Path} has no code yet, and may make what is missing";

    // The goal whose steps make the tables of `source`: the Setup for the program's own. Why there is none is thrown.
    private async ValueTask<Goal> Goal(Source source)
    {
        if (source.Setup is not { } name) return _setup!;
        if (_goal.TryGetValue(name, out var goal)) return goal;
        var found = await _build.Find(name, _setup!, _app);
        if (!found.Success || await found.Value() is not Goal its)
            // one that is refused, or can't be read, is said as the run says it
            throw new global::app.error.AppException(found.Error is { Key: not "GoalNotFound" } error ? error
                : new Error($"The setup goal {name} of the data source {source} isn't there: {found.Error?.Message}", "GoalNotFound", 404));
        if (Is(its, _setup))
            throw new global::app.error.AppException(new Error($"Setup can't be the setup goal of {source}: it makes the program's own database. Give the data source a goal of its own.", "DataSourceNameRefused", 400));
        return _goal[name] = its;
    }

    // The data sources that `goal` sets up: `data` for Setup, none for a goal the program runs.
    private async ValueTask<IReadOnlyList<Source>> Its(Goal goal)
    {
        if (_setup == null) return [];
        if (Is(goal, _setup)) return [data];
        var its = new List<Source>();
        foreach (var (_, source) in await Made())
            try { if (source.Setup != null && Is(goal, await Goal(source))) its.Add(source); }
            // its goal isn't there, so it isn't this one
            catch (global::app.error.AppException) { }
        return its;
    }

    private bool Is(Goal goal, Goal? other) => ReferenceEquals(goal, other) || goal.Address != null && string.Equals(goal.Address, other?.Address, StringComparison.OrdinalIgnoreCase);

    // Whether `action` is one that `goal`, a setup, does each time it runs.
    private bool IsStep(Action action, Goal goal) => goal.Step.Items().SelectMany(step => step.Always).Any(each => ReferenceEquals(each, action));

    // ---- a step that says something of a data source

    /// <summary>Why <paramref name="action"/> can't make a data source where it stands; null when it can.</summary>
    internal async Task<Error?> Validate(db.Source action)
    {
        if (!Is(_build.Built(action.Action.Step!.Goal), _setup) || !IsStep(action.Action, _setup!)) return action.Outside;
        try
        {
            var source = await Said(action);
            if (source.Setup != null) await Goal(source);
            foreach (var other in (await Before(action.Action, _setup!)).Prepend(data))
                if (Twice(source, other) is { } twice) return twice;
            return null;
        }
        catch (global::app.error.AppException stopped) { return stopped.Error; }
    }

    /// <summary>Why <paramref name="action"/> can't set a data source where it stands; null when it can.</summary>
    internal async Task<Error?> Validate(db.Set action)
    {
        var goal = _build.Built(action.Action.Step!.Goal);
        try
        {
            var name = Written(action.Name);
            if ((await Its(goal)).Count > 0) return action.InSetup(name);
            await Find(name, action.Action, goal);
            return null;
        }
        catch (global::app.error.AppException stopped) { return stopped.Error; }
    }

    /// <summary>Why <paramref name="action"/> can't delete a database where it stands, or that one never; null when it
    /// can.</summary>
    internal async Task<Error?> Validate(db.Remove action)
    {
        var goal = _build.Built(action.Action.Step!.Goal);
        try
        {
            var name = Written(action.Name);
            return (await Its(goal)).Count > 0 ? action.InSetup(name) : action.Refused(await Find(name, action.Action, goal));
        }
        catch (global::app.error.AppException stopped) { return stopped.Error; }
    }

    /// <summary>
    /// Why <paramref name="step"/>, whose code is right in itself, can't be a step of the goal it is in, when that is a setup
    /// goal: it does nothing to the database, or it reads a variable that isn't there when the goal runs, which the ones in its
    /// data source's name are and no other. What plang has itself, and what the step's own actions wrote before, it may read.
    /// </summary>
    internal async Task<Error?> Validate(Step step)
    {
        var goal = _build.Built(step.Goal);
        if (Is(goal, _setup) || await Its(goal) is not { Count: > 0 } its) return null;
        var code = step.Code.Every.ToList();
        var at = goal.Step.Items().ToList().FindIndex(each => ReferenceEquals(each, step));
        // the steps indented under it are asked themselves
        if (!code.Any(IsSql) && goal.Step.Body(at).CountRaw == 0)
            return new Error($"It does nothing to the database, and {goal.Name} makes the tables of the data source {its[0]}: each step there does. "
                + "Write this one in a goal the program runs.", "SetupStepRefused", 400);

        using var context = new actor.context.@this(_app, _app.actor.list.System);
        var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var action in code)
        {
            foreach (var variable in action.Variable(context))
                if (variable.IsProgram && !written.Contains(variable.Code.Root.Name) && !context.Variable.Contains(variable.Code.Root.Name)
                    && its.FirstOrDefault(source => !source.Name.Part.Any(part => variable.Equals(part.Variable))) is { } source)
                    return new Error($"{variable.Text} isn't there when {goal.Name} runs. It makes the database of the data source {source}, and has "
                        + (source.Name.Part.Where(part => part.IsVariable).Select(part => part.Text).ToList() is { Count: > 0 } there ? $"{string.Join(" and ", there)} alone." : "no variable."),
                        "SetupVariable", 400);
            written.UnionWith(Bound(action, context));
        }
        return null;
    }

    // The names `action` binds: the ones its step says, and its own where it says none.
    private IEnumerable<string> Bound(Action action, actor.context.@this context)
    {
        if (action.Module[action.Name] is not { } element) return [];
        var variable = _app.type.list[typeof(Variable)];
        return element.Property.Where(slot => slot.Type.Is(variable)).SelectMany(slot => action[slot.Name]?.Variable(context) ?? [])
            .Concat(element.Bound).Select(each => each.Code.Root.Name);
    }

    // ---- which one a step is on

    /// <summary>The last <c>set data source</c> in <paramref name="goal"/> that has run whenever <paramref name="action"/> does;
    /// null when there is none, or when another may have run after it.</summary>
    private Name? Set(Goal goal, Action action)
    {
        Action? set = null;
        return Walk(goal.Step.Items().ToList(), action, ref set) && set?[nameof(db.Set.Name)] is { } name
            ? Written(name.Data(_app.actor.list.System.Context).As<Name>()) : null;
    }

    private bool IsSet(Action action) => action.Module.Handler(action.Name) == typeof(db.Set);

    // Goes through `steps` as they run, until `action`: true once it is there. `set` is the one that holds, null when that isn't
    // sure.
    private bool Walk(List<Step> steps, Action action, ref Action? set)
    {
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            // a goal that is being built has the steps indented under one after it, and one that is built has them in it
            var under = steps.Skip(i + 1).TakeWhile(each => each.Line.Indent > step.Line.Indent).ToList();
            if (Walk(step, [.. step.Code.Items()], under, action, ref set)) return true;
            i += under.Count;
        }
        return false;
    }

    // The same through `code`, actions of `step` one after the other, with the steps `under` it.
    private bool Walk(Step step, List<Action> code, List<Step> under, Action action, ref Action? set)
    {
        Action? before = null;
        // what held where the first condition stands: each branch begins there, and only one of them runs
        Action? gate = null;
        var isGate = false;
        var isSure = true;
        for (var i = 0; i < code.Count; i++)
        {
            var each = code[i];
            if (ReferenceEquals(each, action)) return true;
            if (Held(step, each, before, action, ref set)) return true;
            if (IsSet(each)) set = each;
            // a set that failed, and whose error is taken, has set nothing
            else if (each.Module.Handler(each.Name) == typeof(global::app.module.on.OnError) && before != null && IsSet(before)) set = null;
            before = each.Anchor(before);
            if (each.IsCondition)
            {
                if (!isGate) (gate, isGate) = (set, true);
                var branch = gate;
                if (Walk([.. each.Child.Items().Where(child => under.Count == 0 || child.Line.Number == step.Line.Number)], action, ref branch))
                {
                    set = branch;
                    return true;
                }
                isSure &= ReferenceEquals(branch, gate);
            }
            else if (typeof(ILoop).IsAssignableFrom(each.Module.Handler(each.Name)))
            {
                // what an item's turn sets ends with it
                var turn = set;
                var body = step.Code.Body(each).Items().ToList();
                if (Walk(step, body, [], action, ref turn))
                {
                    set = turn;
                    return true;
                }
                i += body.Count;
            }
        }
        var below = isGate ? gate : set;
        var start = below;
        if (Walk(under, action, ref below))
        {
            set = below;
            return true;
        }
        if (!isSure || !ReferenceEquals(below, start)) set = null;
        return false;
    }

    // The same through the actions `each`, of `step`, holds, which may run and may not: a recovery begins with what held as the
    // action `before` it failed, and what is bound to a moment runs then, whatever holds there.
    private bool Held(Step step, Action each, Action? before, Action action, ref Action? set)
    {
        var isSure = true;
        foreach (var held in each.Action.GroupBy(held => held.Slot))
        {
            var start = each.Module[each.Name]?.Property[held.Key.Name] is { Binds: true } || each.Belongs(before) && before != null && IsSet(before) ? null : set;
            var inside = start;
            if (Walk(step, [.. held.Select(one => one.Action)], [], action, ref inside))
            {
                set = inside;
                return true;
            }
            isSure &= ReferenceEquals(inside, start);
        }
        if (!isSure) set = null;
        return false;
    }

    // ---- what a step does

    /// <summary>Why <paramref name="action"/> can't be a step's as it stands: its SQL doesn't fit the tables of the data source
    /// it is on, or, for a step built before, it touches something else now than its <c>.pr</c> says. Null when it can. A step
    /// that isn't built again is warned of here.</summary>
    internal async Task<Error?> Validate(ISql action)
    {
        var context = action.Context;
        var step = action.Action.Step!;
        var goal = _build.Built(step.Goal);
        var isSaved = !ReferenceEquals(goal, step.Goal);
        try
        {
            if (isSaved && Quoted(step) is { } quoted) return quoted;
            var (touch, source) = await Look(action, goal);
            if (!touch.IsKnown) return new Error($"The {source[0].Kind} database can't say what this SQL does, so a build doesn't take it.", "SqlUnknown", 400);
            var written = action.Action.Property[nameof(ISql.Sql)]?.Properties[Touches];
            var isSame = written != null
                ? await touch.Written(context).Compare(global::app.type.item.@this.Create(written, context), context) == global::app.data.Comparison.Equal
                : !isSaved || touch.Table is not { Count: > 0 };
            if (!isSame) return new Error("The step touches other tables or columns now than when it was built.", "TouchChanged", 409);
            // a step before it with no code yet may set the data source it is on
            if (isSaved && !goal.Step.Items().TakeWhile(each => !each.Code.Every.Any(one => ReferenceEquals(one, action.Action))).Any(each => each.Code.Count == 0)
                && _warned.Add(action.Action))
                foreach (var warning in await Unsure(touch, source, goal)) await action.Action.Warn(warning, context);
            return null;
        }
        catch (global::app.error.AppException stopped) { return stopped.Error; }
    }

    /// <summary>Writes what <paramref name="action"/> touches with its SQL, and warns of what may be a mistake in it.</summary>
    internal async Task<data.@this?> Build(ISql action)
    {
        try
        {
            var goal = _build.Built(action.Action.Step!.Goal);
            var (touch, source) = await Look(action, goal);
            if (!touch.IsKnown) return null;
            var unsure = await Unsure(touch, source, goal);
            foreach (var warning in unsure) await action.Action.Warn(warning, action.Context);
            await foreach (var warning in Warning(action, touch, source[0].Kind, await Setup(source[0], goal) != null))
                await action.Action.Warn(warning, action.Context);
            if (touch.Table is { Count: > 0 }) action.Action.Property[nameof(ISql.Sql)]!.Properties[Touches] = touch.Written(action.Context);
        }
        // why is what it isn't valid for
        catch (global::app.error.AppException) { }
        return null;
    }

    // What `action`, of `goal`, touches, and the data sources that is on: the one it is on, each that its goal sets up, or, when
    // it may be on any, those its SQL fits. Why it can't be a step is thrown.
    private async Task<(Touch Touch, IReadOnlyList<Source> Source)> Look(ISql action, Goal goal)
    {
        if (action.Sql.HasVariable) throw new global::app.error.AppException(action.Variable);
        var its = await Its(goal);
        if (action is ISetup outside && !(its.Count > 0 && IsStep(action.Action, goal))) throw new global::app.error.AppException(outside.Outside);
        if (_missing != null) throw new global::app.error.AppException(_missing);

        var isSetup = its.Count > 0 && !Is(goal, _setup);
        var name = action.Source is { IsInitialized: true } said ? Written(said) : its.Count > 0 ? null : Set(goal, action.Action);
        if (name != null)
        {
            var source = await Find(name, action.Action, goal);
            if (isSetup && its.FirstOrDefault(each => !IsSame(each, name)) is { } other) throw new global::app.error.AppException(action.Beside(other, name));
            if (action is ISetup making && !isSetup && !ReferenceEquals(source, data)) throw new global::app.error.AppException(making.Outside);
            if (!isSetup) its = [source];
        }

        var isAny = its.Count == 0;
        var all = isAny ? (await Before(action.Action, goal)).Prepend(data).Where(source => source.IsMade).ToList() : its;
        var touch = new List<(Source Source, Touch Touch)>();
        foreach (var source in all) touch.Add((source, await Look(action, source, goal)));
        if (isAny) return Fit(touch);

        foreach (var each in touch)
            if (each.Touch.Error is { } unfit)
                throw new global::app.error.AppException(isSetup ? all.Count == 1 ? unfit : new Error($"On the data source {each.Source}: {unfit.Message}", unfit.Key, unfit.Status)
                    : unfit.Key == "SqlInvalid" && action is not ISetup ? await Elsewhere(action, each.Source, unfit, goal) : unfit);
        return (Union(touch), all);
    }

    // Whether `name`, a step's of a setup goal of `source`, says that one's own database: each variable is the one in its name.
    private bool IsSame(Source source, Name name)
        => source.Name.Has(name) && source.Name.Part.Zip(name.Part).All(each => !each.First.IsVariable || each.First.Variable!.Equals(each.Second.Variable));

    // Those of `touch` whose SQL fits, together; when none does, why is thrown, for each of them.
    private (Touch Touch, IReadOnlyList<Source> Source) Fit(List<(Source Source, Touch Touch)> touch)
    {
        var fit = touch.Where(each => each.Touch is { Error: null, IsKnown: true }).ToList();
        if (fit.Count > 0) return (Union(fit), [.. fit.Select(each => each.Source)]);
        if (touch.Find(each => each.Touch.Error == null) is { Touch: { } unknown, Source: var one }) return (unknown, [one]);
        if (touch.Count == 1) throw new global::app.error.AppException(touch[0].Touch.Error!);
        // what is wrong with the step itself is said before what its data source hasn't got, and that before what isn't built
        var error = touch.Select(each => each.Touch.Error!).ToList();
        throw new global::app.error.AppException(error.Find(each => each.Key is not ("SqlInvalid" or "SetupNotBuilt")) ?? error.Find(each => each.Key == "SetupNotBuilt")
            ?? new Error($"The SQL fits none of the data sources. {string.Join(" ", touch.Select(each => $"In {each.Source}: {each.Touch.Error!.Message}"))}", "SqlInvalid", 400) { list = error });
    }

    private Touch Union(List<(Source Source, Touch Touch)> touch) => touch.Count == 1 ? touch[0].Touch : new()
    {
        Table = touch.Exists(each => each.Touch.Table == null) ? null : [.. touch.SelectMany(each => each.Touch.Table!)],
        Text = touch[0].Touch.Text,
    };

    // The goal whose steps say which tables `source` has, for a step of `goal`. Null when they aren't known: it is somebody
    // else's database, or `goal` is Setup, which is built before the goal that makes them.
    private async ValueTask<Goal?> Setup(Source source, Goal goal)
    {
        if (!source.IsMade) return null;
        var setup = await Goal(source);
        return Is(goal, _setup) && !Is(setup, _setup) && setup.Step.Items().Any(step => step.Code.Count == 0) ? null : setup;
    }

    // What `action`, of `goal`, does to the database of `source`: as the steps that set it up make it, or for one of those as the
    // ones before it do.
    private async Task<Touch> Look(ISql action, Source source, Goal goal)
    {
        var context = action.Context;
        if (await Setup(source, goal) is not { } setup) return await (await source.Schema(null, [], context)).Touch(action);
        var steps = setup.Step.Items().ToList();
        var isIts = Is(goal, setup);
        if (isIts && steps.FindIndex(step => step.Code.Every.Any(each => ReferenceEquals(each, action.Action))) is >= 0 and var at) steps = steps[..at];
        var touch = await (await source.Schema(setup, steps, context)).Touch(action);

        // what isn't there may be what a step with no code yet makes
        if (touch.Error is not { Key: "SqlInvalid" } unfit || steps.Find(step => step.Code.Count == 0) is not { } open) return touch;
        return new() { Error = isIts ? new Error($"{unfit.Message} {Open(open, setup)}.", unfit.Key, unfit.Status)
            : new Error($"{Open(open, setup)}: {setup.Name} isn't built. Fix that step and build again.", "SetupNotBuilt", 400) };
    }

    // ---- a path that names a table

    /// <summary>The tables <paramref name="source"/> has for the step that names one: what a step on a database there is looked
    /// at on. Not known while a step that makes them has no code.</summary>
    private protected override async Task<IReadOnlyList<Table>?> Table(Source source, actor.context.@this context)
    {
        if (_missing != null) throw new global::app.error.AppException(_missing);
        if (await Setup(source, _build.Built(context.call.Step!.Goal)) is not { } setup || setup.Step.Items().Any(step => step.Code.Count == 0)) return null;
        return await (await source.Schema(setup, setup.Step.Items(), context)).Table(context);
    }

    // `unfit`, why the SQL of `action`, of `goal`, doesn't fit `source`, with the data sources it fits, when there are any.
    private async Task<Error> Elsewhere(ISql action, Source source, Error unfit, Goal goal)
    {
        var fit = new List<Source>();
        foreach (var each in (await Before(action.Action, goal)).Prepend(data))
            if (!ReferenceEquals(each, source) && await Setup(each, goal) != null && await Look(action, each, goal) is { Error: null, IsKnown: true }) fit.Add(each);
        return fit.Count == 0 ? unfit : Elsewhere(source, fit, unfit);
    }

    // ---- what may be a mistake

    // What isn't sure of a step of `goal` that is on `source` and does `touch`: which of them it is on, or what is in it.
    private async Task<List<Error>> Unsure(Touch touch, IReadOnlyList<Source> source, Goal goal)
    {
        var unsure = new List<Error>();
        if (source.Count > 1 && touch.Table is not { Count: 0 } && (await Its(goal)).Count == 0)
            unsure.Add(new Error($"The SQL fits the data sources {string.Join(" and ", source)}, and it runs on the one that is set where the step runs. "
                + $"Say which: in data source {source[0]}.", "DataSourceUnsaid", 400));
        foreach (var each in source)
            if (await Setup(each, goal) == null)
                unsure.Add(new Error($"The data source {each} {(each.IsMade ? "isn't built yet" : "has no setup goal")}, so its tables aren't known and the SQL wasn't checked on them.",
                    "DataSourceUnchecked", 400));
        return unsure;
    }

    // What may be a mistake in `action`, and may be right: said, and the step is built. Without `isKnown` the tables aren't.
    private async IAsyncEnumerable<Error> Warning(ISql action, Touch touch, string kind, bool isKnown)
    {
        var step = action.Action.Step!;
        if (touch.Table == null && isKnown)
        {
            yield return new Error($"The {kind} database can't say which columns the SQL touches, so the .pr doesn't either.", "ColumnsUnknown", 400);
            yield break;
        }
        // a step writes a % that opens no variable as \%, and the SQL may have it without the \
        var plain = step.Text.Replace("\\%", "%");
        foreach (var text in touch.Text)
            if (text.Any(char.IsLetter) && !plain.Contains(text.Replace("\\%", "%"), StringComparison.OrdinalIgnoreCase))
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
        if (touch.Table == null || touch.Table.Any(table => table.IsWhole)) yield break;
        foreach (var name in touch.Table.SelectMany(table => table.Table.Column.Select(column => (Column: column.Name, Table: table.Table.Name))).DistinctBy(each => each.Column, StringComparer.OrdinalIgnoreCase))
            if (word.Contains(name.Column) && !touch.Table.Any(each => each.Has(name.Column) || string.Equals(each.Table.Name, name.Column, StringComparison.OrdinalIgnoreCase)))
                yield return new Error($"The step says {name.Column}, a column of {name.Table}, and the SQL doesn't name it.", "ColumnNotUsed", 400);
    }

    // The words of `text`, a step's, but for its variables and what stands in quotes.
    private IEnumerable<string> Words(string text)
    {
        foreach (var variable in new global::app.type.item.variable.parser.@this(text, _app.type.list).Variable) text = text.Replace(variable.Text, " ");
        return Regex.Matches(Regex.Replace(text, "\"[^\"]*\"", " "), @"\w+").Select(word => word.Value);
    }

    // What is wrong with the words of `step` when a text after a like in it holds a variable: whoever wrote '%apple%' may mean the
    // word between two of SQL's own signs, and it reads the variable. Null when none does.
    private Error? Quoted(Step step)
    {
        foreach (Match like in Regex.Matches(step.Text, """\blike\s*(?:'(?<text>[^']*)'|"(?<text>[^"]*)")""", RegexOptions.IgnoreCase))
            if (new global::app.type.item.variable.parser.@this(like.Groups["text"].Value, _app.type.list).Variable is [var variable, ..])
            {
                var word = variable.Text.Trim('%');
                return new Error($"Step {step.Index} (\"{step.Text}\"): {like.Value} reads the variable {variable.Text}, in quotes too. "
                    + $"For the word, write like '\\%{word}\\%', or contains {word}. For what the variable holds, write contains {variable.Text}.", "LikeVariable", 400);
            }
        return null;
    }

    // ---- who writes the steps

    /// <summary>The tables a step of <paramref name="goal"/> may use, for who writes its steps: each its name and its columns,
    /// with their types, and its data source when there is another than the program's own. Empty when no step is to use a
    /// database, or Setup can't be read yet. A step that can't be asked about as it is written is an error.</summary>
    internal async Task<data.@this> Table(Goal goal, actor.context.@this context)
    {
        var type = context.App.type.list;
        var all = new global::app.type.item.list.@this(new List<object?>(), type["list"]);
        var steps = goal.Step.Items().Where(step => step.Pick.Listed.Any(listed => listed.Name.StartsWith("db.", StringComparison.Ordinal))).ToList();
        if (steps.Count == 0) return context.Ok(all);
        if (steps.Where(step => !step.IsAnswered).Select(Quoted).FirstOrDefault(quoted => quoted != null) is { } quoted) return context.Error(quoted);
        if (_setup == null) return context.Ok(all);
        try
        {
            var made = await All();
            foreach (var source in made.Prepend(data).Where(source => IsShown(source.Name.Text)))
            {
                var row = new dict(type["dict"]);
                if (made.Count > 0) row = row.Set("source", source.Name.Text);
                if (!source.IsMade) all = all.Add(row.Set("name", "").Set("column", new global::app.type.item.list.@this(new List<object?>(), type["list"])));
                else if (source.Setup == null || await IsThere(source))
                    foreach (var table in await (await source.Schema(await Goal(source), (await Goal(source)).Step.Items(), context)).Table(context))
                        if (IsShown(table.Name))
                            all = all.Add(row.Set("name", table.Name).Set("column", table.Column.Where(column => IsShown(column.Name)).Aggregate(
                                new global::app.type.item.list.@this(new List<object?>(), type["list"]),
                                (columns, column) => columns.Add(new dict(type["dict"]).Set("name", column.Name).Set("type", IsShown(column.Type) ? column.Type : "")))));
            }
            return context.Ok(all);
        }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }

        // whether its setup goal is there: a step that says it wrong is refused where it is asked about itself
        async ValueTask<bool> IsThere(Source source)
        {
            try { return await Goal(source) != null; }
            catch (global::app.error.AppException) { return false; }
        }
    }

    // Whether `name` is shown in a message: one on one line, and no longer than a name is.
    private bool IsShown(string name) => name.Length <= 64 && !name.Any(char.IsControl);
}
