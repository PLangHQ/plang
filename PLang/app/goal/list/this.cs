using app.actor.context;
using app.error;

namespace app.goal.list;

/// <summary>
/// The app's goals — the goals read so far, one per <c>.pr</c>. Its own work: reading a <c>.pr</c>
/// (<see cref="Load"/>), the goal a call names from where it is called (<see cref="Find"/>), every goal
/// of the app and of <c>/system/</c> (<see cref="Walk()"/>, reading each <c>.pr</c> as it is reached), and
/// setup. One goal is picked by its address through the type: <c>app.goal.Get("/system/error/show")</c>.
/// </summary>
public sealed class @this : global::app.type.item.list.structure<goal.@this>,
    global::app.type.item.setting.ISetting<global::app.goal.list.setting.@this>
{
    internal app.@this App { get; }

    /// <summary>
    /// Run-once setup execution system.
    /// </summary>
    public setup.@this Setup { get; }

    // The .goal files every goal comes from, in plang form, the app's before the system's — listed once,
    // again after a goal is added (a build writes a .pr, then adds its goal).
    private IReadOnlyList<global::app.type.item.path.@this>? _app, _system;

    /// <summary>The goals of <paramref name="app"/> — the list is born knowing the App it loads for.</summary>
    public @this(app.@this app) : base(new List<object?>(), app.type.list[typeof(@this)])
    {
        App = app;
        Setup = new setup.@this(this);
    }

    // A replace of the goal held from a .pr is one step: two reads adding the same .pr at once never both stay.
    private readonly object _gate = new();

    // The .pr reads in flight, by the .pr: the apps loading one goal at once make one read.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<global::app.type.item.path.@this, Task<data.@this>> _reading = new();

    /// <summary>
    /// The goal <paramref name="source"/> (a <c>.goal</c>) is built to, as this app loads it from its .pr: the one held
    /// while its .pr is as it was read; else, while its origin's goals are this app's too, the one its origin loads, as
    /// itself; else this app's own read — one read in flight for each .pr. A setup goal is refused — it runs only
    /// through setup.
    /// </summary>
    internal async Task<data.@this> Load(global::app.type.item.path.@this source)
    {
        var context = App.actor.list.System.Context;
        // a goal is built from a file: its .pr lies beside it
        if (source is not global::app.type.item.path.file.@this file)
            return context.Error(new global::app.error.@this($"{source}: a goal is built from a .goal file, which this isn't", "GoalNotAFile", 400));
        var pr = file.Pr;
        var loaded = await Fresh(pr, context) is { } goal ? context.Ok(goal)
            : await Inherited(source, context) ?? await Unbuilt(pr, source, context) ?? await Read(pr, context);
        if (loaded.Success && await loaded.Value() is goal.@this { IsSetup: true })
            return context.Error(new global::app.error.@this($"{pr}: a setup goal runs only through setup.", "SetupGoal", 400));
        return loaded;
    }

    // The refusal of a .goal with no .pr; null when it is built.
    private async Task<data.@this?> Unbuilt(global::app.type.item.path.@this pr, global::app.type.item.path.@this source,
        actor.context.@this context)
        => await (await pr.Exists(context)).ToBooleanAsync() ? null
            : context.Error(new global::app.error.@this($"Goal {source} isn't built; run plang build", "GoalNotBuilt", 404));

    // The goal held from `pr` while its .pr is as it was read; null when none is held, or the file changed since —
    // then it is read again.
    private async Task<goal.@this?> Fresh(global::app.type.item.path.@this pr, actor.context.@this context)
        => this[pr] is { } goal && _stamp.TryGetValue(goal, out var stamp) && await stamp.IsFresh(context) ? goal : null;

    // What this list knows of the .pr each goal it holds was read from, kept with the goal: whether it is still the one
    // to answer is the list's question, as the list is what holds it.
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<goal.@this, stamp> _stamp = new();

    /// <summary>A goal's .pr as this list read the goal from it — each kind says whether the file is still as it was.</summary>
    private abstract record stamp
    {
        internal abstract Task<bool> IsFresh(actor.context.@this context);

        /// <summary>Not read from a file (added as it is, or held by the app's origin): the goal is as it is.</summary>
        internal sealed record none : stamp
        {
            internal override Task<bool> IsFresh(actor.context.@this context) => Task.FromResult(true);
        }

        /// <summary>Read from a file whose stat failed: what it held is unknown, so it is read again.</summary>
        internal sealed record unknown : stamp
        {
            internal override Task<bool> IsFresh(actor.context.@this context) => Task.FromResult(false);
        }

        /// <summary>Read from <paramref name="Pr"/> with <paramref name="Stat"/>: still as it was while its stat is the same.</summary>
        internal sealed record stat(global::app.type.item.path.@this Pr, global::app.type.item.path.@this.StatInfo Stat) : stamp
        {
            internal override async Task<bool> IsFresh(actor.context.@this context)
                => await Pr.Stat(context) is { Success: true } now && await now.Value() is { } info && info.Same(Stat);
        }
    }

    // The goal at `source` as the app's origin loads it, as itself — held by this app too and loaded here through this
    // app's own on.load; null when the origin gives none. A goal never goes up from a sub app: the parent reads it, so
    // nothing of this app is in a goal its sub apps share.
    private async Task<data.@this?> Inherited(global::app.type.item.path.@this source, actor.context.@this context)
    {
        if (await App.origin.Goal(source, App) is not { } loaded) return null;
        if (!loaded.Success || await loaded.Value() is not goal.@this inherited) return loaded;
        Add(inherited);
        return await (await context.Actor!.@event.On(inherited)).load.after.Start(inherited, context.Ok(inherited), context);
    }

    // The read of `pr` — one at a time for each .pr: a load that finds one in flight awaits it. Whoever takes the slot
    // asks for the held goal again first: a read that ended between that load's ask and its turn has added it.
    internal async Task<data.@this> Read(global::app.type.item.path.@this pr, actor.context.@this context)
    {
        var ours = new TaskCompletionSource<data.@this>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (_reading.TryAdd(pr, ours.Task) is false && _reading.TryGetValue(pr, out var inFlight)) return await inFlight;
        try
        {
            var answer = await Fresh(pr, context) is { } goal ? context.Ok(goal) : await Decode(pr, context);
            ours.SetResult(answer);
            return answer;
        }
        catch (Exception ex)
        {
            ours.SetException(ex);
            throw;
        }
        finally { _reading.TryRemove(new KeyValuePair<global::app.type.item.path.@this, Task<data.@this>>(pr, ours.Task)); }
    }

    // One .pr decoded into a goal and held here, through the goal's load: what the asker bound before a goal loads is the
    // goal type's, handed the .pr (there is no goal yet), and a failure or a Handled answer is the load's answer with
    // nothing read; what is bound after it runs on the goal's own moments, handed the goal.
    private async Task<data.@this> Decode(global::app.type.item.path.@this pr, actor.context.@this context)
    {
        if (await (await context.Actor!.@event.On(App.goal.type)).load.before.Start(pr, context, context.Ok()) is { } answer
            && (!answer.Success || answer.Handled))
            return answer;
        try
        {
            // the .pr as it is before the read: a change during it is read again on the next use
            var stat = await pr.Stat(context);
            // The .pr lands as a file reference; its value is the content its format decodes — a goal.
            var read = await pr.Read(context);
            var content = read.Success ? await read.Value() : null;
            if (!read.Success || content is null || content.IsNull)
                return context.Error(read.Error ?? new global::app.error.@this($"Failed to read goal file: {pr}"));
            if (content is not goal.@this goal)
                return context.Error(read.Error ?? new global::app.error.@this(
                    $"Failed to parse goal file: {pr} — read produced {content.GetType().Name}, not a goal"));

            // the stamp holds the .pr the goal itself has
            Add(goal, stat.Success && await stat.Value() is { } info && goal.Pr is { } path
                ? new stamp.stat(path, info) : new stamp.unknown());
            return await (await context.Actor!.@event.On(goal)).load.after.Start(goal, read, context);
        }
        // a refused .pr names itself — its reader was born knowing the file
        catch (Exception ex)
        {
            return context.Error(global::app.error.@this.FromException(ex));
        }
    }

    /// <summary>
    /// Adds a goal read from its <c>.pr</c>; the goal held from the same <c>.pr</c> gives way.
    /// </summary>
    public void Add(goal.@this goal) => Add(goal, new stamp.none());

    // Adds `goal`, kept with what this list knows of the .pr it was read from.
    private void Add(goal.@this goal, stamp stamp)
    {
        if (goal.Pr is not { } pr)
            throw new ArgumentException($"Goal '{goal.Name}' must have a Path set. Its .pr is derived from Path and is required for keying.");
        lock (_gate)
        {
            // the goal held from the same .pr gives way, in its place (Fit)
            base.Add((global::app.type.item.@this)goal);
            _stamp.AddOrUpdate(goal, stamp);
            _app = _system = null;
            _found = null;
        }
    }

    /// <summary>
    /// The goal a call names, as seen from the goal it is called FROM. The caller's own chain answers
    /// first — the caller itself, one of its children, then each ancestor and ITS children — so a child
    /// goal in the same file cannot be shadowed. Then the goals already read. Not read yet → the <c>.goal</c> the
    /// name writes loads: beside the caller (a slash-qualified name also walks the caller's ancestor folders — it
    /// may live in a sibling's), then from the app root. Each is resolved from its plang form, so a
    /// <c>/system/</c> goal is the app's own before the os's. An app-absolute name (<c>/system/builder/X</c>) skips
    /// the caller's folders. A miss (NotFound) when no goal answers to the name; a <c>.goal</c> with no <c>.pr</c>
    /// answers <c>GoalNotBuilt</c>; one whose <c>.pr</c> doesn't load answers why. A caller that is another app's goal
    /// (a maker's goal running in a sub app) is answered in its own app: a call finds its goal in the app its caller goal
    /// is, never redirected by the app it runs in; a caller of no app (the os's, one made outside a list) here.
    /// </summary>
    public async Task<data.@this<goal.@this>> Find(string name, goal.@this? caller = null, CancellationToken cancellationToken = default)
    {
        if (caller?.App is { } home && home != App) return await home.goal.list.Find(name, caller, cancellationToken);
        var context = App.actor.list.System.Context;
        if (string.IsNullOrEmpty(name)) return data.@this<goal.@this>.From(context.NotFound(name));
        // A name never climbs out of the folder it is written for: whoever writes the name (an input, an llm's
        // answer) can't pick a goal outside it. Refused before anything is resolved, which would fold the `..` away.
        if (name.Split('/', '\\').Contains(".."))
            return context.Error<goal.@this>(new Error(
                $"'{name}' climbs out of its folder ('..'): a goal is called by its name from where it is written, never above it",
                "GoalNameClimbs", 400));
        // a name with a wildcard names goals, never one: the pattern of them, so a goal loaded later is named too
        if (name.IndexOfAny(['*', '?']) >= 0) return context.Ok<goal.@this>(new goal.pattern.@this(name, caller?.Folder, App.type.list, context));

        if (Chain(caller).FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)) is { } near)
            return context.Ok(near);

        // a name is the goal beside its caller before any other of that name: one already read there, then one there on
        // disk; only then one read anywhere, then the app root's
        var folder = caller?.Folder;
        var read = Found;
        var goals = read.Goals;
        if (folder != null && Goal(name, read.In(folder)) is { } beside) return context.Ok(beside);

        var source = name.EndsWith(".goal", StringComparison.OrdinalIgnoreCase) ? name : name + ".goal";
        if (!source.StartsWith('/') && !source.StartsWith('\\') && folder != null)
        {
            // a bare name looks in the caller's own folder only; a slash-qualified one walks up to the root's
            var walks = source.Contains('/') || source.Contains('\\');
            for (var at = folder; at.Raw is not ("/" or "\\" or "." or ""); at = at.Parent)
            {
                var found = await Open(at.Combine(source).Raw);
                if (found.IsInitialized) return found;
                if (!walks) break;
            }
        }
        if (Goal(name, goals) is { } match) return context.Ok(match);
        return await Open("/" + source.TrimStart('/', '\\'));

        // opens the goal the .goal at `raw` is built to, resolved as written (the app's /system/ first); its name is
        // a goal's, compared as plang names are (case aside) — its folder is a path, as written
        async Task<data.@this<goal.@this>> Open(string raw)
        {
            var at = global::app.type.item.path.@this.Resolve(raw, context);
            if (!await (await at.Exists(context)).ToBooleanAsync())
            {
                if (await Spelled(at) is not { } file) return data.@this<goal.@this>.From(context.NotFound(name));
                at = global::app.type.item.path.@this.Resolve(at.Parent.Combine(file).Raw, context);
            }
            return data.@this<goal.@this>.From(await Load(at));
        }

        // The .goal file in `at`'s folder whose goal name is `at`'s, spelled as the file is; null when none answers to
        // the name.
        async Task<string?> Spelled(global::app.type.item.path.@this at)
        {
            await foreach (var file in Beside(at.Parent, context))
                if (file.Stem.Equals(at.Stem))
                    return file.Name.ToString();
            return null;
        }
    }

    // The goals a name may be, as this list holds them now: made at the first find after a goal comes in (Add lets it go
    // whole), kept for every find until then — made under the gate Add takes, so it is never made from the goals before
    // an Add and kept after it. Add (which adds a goal, and replaces the one held from the same .pr) is the one writer of
    // this list's goals, and lets it go under that gate.
    private found Found
    {
        get
        {
            if (System.Threading.Volatile.Read(ref _found) is { } found) return found;
            lock (_gate) return _found ??= new found(Items().Where(g => !g.IsSetup).Reverse().ToList());
        }
    }
    private found? _found;

    /// <summary>The goals a call's name may be: every one read but a setup goal, in the order they were first read, the
    /// last first (a goal read again keeps its place, so which one a name finds never hangs on which file was saved last);
    /// and those of each folder,
    /// kept per folder once asked. One object, so a goal coming in lets both go at once.</summary>
    private sealed class found(List<goal.@this> goals)
    {
        internal List<goal.@this> Goals { get; } = goals;

        // the goals in each folder asked
        private readonly System.Collections.Concurrent.ConcurrentDictionary<global::app.type.item.path.@this, List<goal.@this>> _in = new();

        /// <summary>Those of the goals in <paramref name="folder"/>.</summary>
        internal List<goal.@this> In(global::app.type.item.path.@this folder)
            => _in.TryGetValue(folder, out var kept) ? kept : _in.GetOrAdd(folder, at => Goals.Where(g => at.Equals(g.Folder)).ToList());
    }

    // The goals a caller reaches by name before anything is read: the caller itself and its children, then each
    // ancestor and its children — in that order, so a child goal in the same file cannot be shadowed.
    private IEnumerable<goal.@this> Chain(goal.@this? caller)
    {
        for (var g = caller; g != null; g = g.Parent)
        {
            yield return g;
            foreach (var child in g.Child.Items()) yield return child;
        }
    }

    // The .goal files in `folder` — in each place it names (a /system/ one the app's own, then the os's).
    private async IAsyncEnumerable<global::app.type.item.path.@this> Beside(global::app.type.item.path.@this folder,
        global::app.actor.context.@this context)
    {
        foreach (var each in folder.Place(context))
        {
            if (!await (await each.Exists(context)).ToBooleanAsync()) continue;
            var listed = await each.List("*.goal", recursive: false, context);
            if (!listed.Success || await listed.Value() is not { } files) continue;
            foreach (var file in files.Items()) yield return file;
        }
    }

    // The goal already read, of goals (the last first read first, no setup goal: one runs only through setup, never by a
    // call), that a call's name writes: an address (a name that starts with /) by its .goal or .pr path exactly; any other
    // by its name (the last first read wins — sub-goals in different files may share one), its path in any of the forms a call writes, or,
    // slash-qualified, a name whose folder is part of it (BuildGoal/Start is Start in a BuildGoal folder).
    private goal.@this? Goal(string name, List<goal.@this> goals)
    {
        if (name.EndsWith(".goal", StringComparison.OrdinalIgnoreCase)) name = name[..^5];
        var isAddress = name.StartsWith('/') || name.StartsWith('\\');

        if (!isAddress && goals.FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)) is { } named)
            return named;

        var leaf = name.TrimStart('/', '\\').Replace('\\', '/');
        bool Written(string? canonical) => canonical != null
            && (canonical.Equals("/" + leaf, StringComparison.OrdinalIgnoreCase)
                || canonical.Equals("/" + leaf + ".goal", StringComparison.OrdinalIgnoreCase)
                || (!isAddress && (canonical.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                    || canonical.Equals(leaf + ".goal", StringComparison.OrdinalIgnoreCase))));
        if (goals.FirstOrDefault(g => Written(g.Path?.ToString().Replace('\\', '/'))
                                     || Written(g.Pr?.ToString().Replace('\\', '/'))) is { } byPath)
            return byPath;

        if (!isAddress && (name.Contains('/') || name.Contains('\\')))
        {
            var qualified = "/" + leaf;
            var leafName = qualified[(qualified.LastIndexOf('/') + 1)..];
            return goals.FirstOrDefault(g => string.Equals(g.Name, leafName, StringComparison.OrdinalIgnoreCase)
                && g.Address?.Replace('\\', '/') is { } address
                && address.EndsWith(qualified, StringComparison.OrdinalIgnoreCase));
        }
        return null;
    }

    /// <summary>Every goal, with no asker: a C# lookup without a request is the app asking as itself,
    /// which is the system actor.</summary>
    internal override IAsyncEnumerable<goal.@this> Walk() => Walk(null, App.actor.list.System.Context);

    /// <summary>
    /// Every goal of the app — and of <c>/system/</c>, unless the setting says <c>os: false</c> — one per
    /// <c>.goal</c>, the app's copy of a system goal winning; the private goals under each too when the
    /// setting's <c>visibility</c> asks for them. The goals already held come first; each other <c>.goal</c>
    /// is read from its <c>.pr</c> when the walk reaches it (once: a goal read is held), so a walk that stops at a
    /// match reads no further. A <c>.goal</c> not built, or whose <c>.pr</c> doesn't read (an older format), is
    /// left out, and said so on the debug channel.
    /// </summary>
    internal override async IAsyncEnumerable<goal.@this> Walk(global::app.type.item.dict.@this? setting,
        global::app.actor.context.@this context)
    {
        // goal.list's setting as the asker's actor sees it (its defaults, a saved row, this run's), the
        // call's own values on top through the one convert walk — onto this walk's own copy
        var wants = await context.Setting.Get<setting.@this>();
        if (setting != null)
        {
            wants = (global::app.goal.list.setting.@this)wants.Copy();
            var given = setting.KeyNames.ToDictionary(k => k, k => setting.Stored(k), StringComparer.OrdinalIgnoreCase);
            var applied = wants.Apply(given, context);
            // a walk streams its goals, so a setting it refuses (an option that isn't one) travels as its Error
            if (!applied.Success) throw new global::app.error.AppException(applied.Error!);
        }
        var goals = Items().Where(g => !g.IsSetup && (wants.Os.Value || !g.IsSystem)).ToList();
        foreach (var goal in goals)
            foreach (var one in wants.Of(goal)) yield return one;

        // the .goal files are the app's own: listed once, as the system
        var system = App.actor.list.System.Context!;
        _app ??= await Listed(global::app.type.item.path.@this.Resolve("/", system));
        _system ??= await Listed(App.filesystem.os.Combine("system"));

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in wants.Os.Value ? _app.Concat(_system) : _app)
        {
            if (!seen.Add(source.Raw) || goals.Any(g => source.Equals(g.Path))) continue;
            var loaded = await Load(source);
            if (!loaded.Success)
            {
                await (App.debug?.Write($"goal.list: {source} left out — {loaded.Error?.Message}", system) ?? Task.CompletedTask);
                continue;
            }
            if (await loaded.Value() is not goal.@this goal || goal.IsSetup) continue;
            foreach (var one in wants.Of(goal)) yield return one;
        }
    }

    // The .goal files under `root`, in plang form — none in a dot-folder (.build, .bot, .data, .git, …): those
    // are never an app's goals.
    private async Task<IReadOnlyList<global::app.type.item.path.@this>> Listed(global::app.type.item.path.@this root)
    {
        var context = App.actor.list.System.Context!;
        var exists = await root.Exists(context);
        if (!exists.Success || !await exists.ToBooleanAsync()) return [];
        var listed = await root.List("*.goal", recursive: true, context);
        if (!listed.Success || await listed.Value() is not { } files) return [];
        return files.Items().Where(f => f.ToString() is { } plang
                && !plang.Replace('\\', '/').Contains("/.", StringComparison.Ordinal)).ToList();
    }

    /// <summary>The goal read from <paramref name="pr"/>, when it is held; null when it isn't. Found in one look: the
    /// list's index of its rows, which no edit leaves behind.</summary>
    public goal.@this? this[global::app.type.item.path.@this pr] => Row(pr) switch
    {
        data.@this d => d.Peek() as goal.@this,
        var row => row as goal.@this,
    };

    // A goal is found by its .pr. It is a fact of the goal by the time the list holds it: its Path is set as it is
    // made (the reader, a build) and a sub-goal, whose .pr is its parent's, is never a row; nothing changes a held
    // goal's Path or Parent.
    private protected override object? Key(object? row) => ((row is data.@this d ? d.Peek() : row) as goal.@this)?.Pr;

    /// <summary>A goal coming in from a .pr a held goal was read from takes that goal's place: one goal per .pr, however
    /// it is added (a read, a build, a step's <c>list.add</c>). Its row is found in one look. O(log n).</summary>
    private protected override Edit Fit(Edit edit, Keys? index)
        => edit is { Out: 0, In.Count: 1 } && Key(edit.In[0]) is { } pr && index?.At(pr) is int at
            ? new Edit(at, 1, edit.In)
            : edit;
}
