using app.test;

namespace app.test.list;

/// <summary>
/// The run's tests — a list of them, reached at <c>app.test.list</c>; one is picked by its goal's address
/// through the type (<c>app.test.Get("/test/x/Start")</c>). Holds what a run comes to (<see cref="Report"/>)
/// and whether one is running: the app is testing while a <see cref="Session"/> is open. How a run runs is
/// test's setting (<c>%!app.test.setting%</c>), read where it's needed.
/// </summary>
public sealed class @this : global::app.type.item.list.structure<global::app.test.@this>
{
    private readonly global::app.@this _app;

    public @this(global::app.@this app) : base(new List<object?>(), app.type.list[typeof(@this)])
    {
        _app = app;
        Report = new(this, app.type.list);
    }

    /// <summary>What the run comes to.</summary>
    public global::app.test.report.@this Report { get; }

    /// <summary>The run's open session, on whichever of the app's actors it was opened; null when the app is
    /// not testing. The one answer to "are we testing".</summary>
    public global::app.channel.type.test.@this? Session
        => _app.actor.list.Items().Select(a => a.Channel[typeof(global::app.channel.type.test.@this)])
            .OfType<global::app.channel.type.test.@this>().FirstOrDefault();

    /// <summary>Opens a session on the actor test's setting names: the run's own, or (given its test) the
    /// one a test's App writes into.</summary>
    public async Task<global::app.channel.type.test.@this> Open(global::app.test.@this? test = null)
    {
        // opened on the default actor first: the app is testing from here, so a store its setting's read opens (the
        // settings' own) opens in memory
        var user = _app.actor.list.User;
        var session = new global::app.channel.type.test.@this(user.Channel, test);
        // the channel the default actor has under the session's name (a test's own session is its output)
        var channel = user.Channel.Get(session.Name);
        user.Channel.Register(session);
        // then where test's setting says, when that is another actor: the session moves there — opened on it first, so
        // the app never stops testing, then the default actor given back its channel; one session is left, never two
        var actor = await Actor();
        if (actor == global::app.actor.Name.user) return session;
        var name = session.Name;
        session = Open(_app.actor.list[actor], test);
        // its own: a channel by that name read through the channels under it (its maker's) was never the user's to give back
        if (channel != null && ReferenceEquals(channel.Channels, user.Channel)) await user.Channel.Set(channel);
        else await user.Channel.Remove(name, user.Context);
        return session;
    }

    /// <summary>Opens a session on <paramref name="actor"/> — the one test's setting names, read by a caller that can
    /// wait for it.</summary>
    public global::app.channel.type.test.@this Open(global::app.actor.@this actor, global::app.test.@this? test = null)
    {
        var session = new global::app.channel.type.test.@this(actor.Channel, test);
        actor.Channel.Register(session);
        return session;
    }

    /// <summary>Closes the open session, if there is one.</summary>
    public async Task Close()
    {
        if (Session is { } session) await session.Actor.Channel.Remove(session.Name, session.Actor.Context);
    }

    // The name of the actor test's setting names — one of the app's, which the actor list holds by it.
    private async Task<global::app.actor.Name> Actor()
        => (await _app.actor.list.System.Context.Setting.Get<global::app.test.setting.@this>()).Actor;

    /// <summary>The App this run belongs to — reporters read its version for drift.</summary>
    internal global::app.@this App => _app;

    // What's tested, as written (each a path from the app's root); null: the whole app. And the finding of its tests,
    // made by the first read; the two agree under one lock (a write after the find has begun is refused).
    private System.Collections.Generic.List<global::app.type.item.path.@this>? _given;
    private Task<data.@this>? _found;
    private readonly object _finding = new();

    /// <summary>Hands the list what's tested — <c>--test.list=["module/math","module/list"]</c>,
    /// <c>--test={"list":…}</c>: paths, one or a list, text or path, each made a path from the app's root as it is
    /// written (<c>module/math</c> is <c>/module/math</c> wherever it is read). Nothing is found here: the first read
    /// finds the tests under them. Refused once they are found: what was tested is what the run holds.</summary>
    public async System.Threading.Tasks.ValueTask<data.@this> Set(object? value, actor.context.@this context)
    {
        var root = _app.actor.list.System.Context;
        var given = value is data.@this data ? await data.Value() : value;
        var paths = new System.Collections.Generic.List<global::app.type.item.path.@this>();
        if (given is not null)
            foreach (var row in ((global::app.type.item.list.@this)root.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.path.@this>)]
                         .Make(given, root)).Items(root))
            {
                if (!row.Success) return row;
                paths.Add((await row.Value<global::app.type.item.path.@this>())!);
            }
        lock (_finding)
        {
            if (_found is not null)
                return context.Error(new global::app.error.@this(
                    "what's tested is named before its tests are found; they already are", "AlreadyFound", 400));
            _given = paths;
        }
        return context.Ok(this);
    }

    /// <summary>The tests under what's tested, found once, by the first asker: a file is that test, a folder every test
    /// under it, in the order named; given nothing, every test in the app. A path that can't be listed is the answer.</summary>
    public Task<data.@this> Find()
    {
        lock (_finding) return _found ??= Found(_given ?? [_app.filesystem.root]);

        async Task<data.@this> Found(System.Collections.Generic.IEnumerable<global::app.type.item.path.@this> roots)
        {
            var found = await Discover(roots, null, null, _app.actor.list.System.Context);
            if (!found.Success) return found;
            if (await found.Value() is global::app.type.item.list.@this<global::app.test.@this> tests)
                foreach (var test in tests.Items()) Add(test);
            return found;
        }
    }

    /// <summary>
    /// Runs the tests <paramref name="given"/> holds, as many at once as test's setting says (≤ 0: one per
    /// processor), each running itself in an App of its own — the file is the App boundary. A test that isn't
    /// Ready is recorded, not run. A test's failure is its outcome, never the run's: the others run on.
    /// Answers the tests, each carrying its outcome, its coverage merged into this run's; tests found elsewhere (a
    /// goal's own discovery) join this list, in the order given.
    /// </summary>
    public async Task<global::app.type.item.list.@this<global::app.test.@this>> Start(
        global::app.type.item.list.@this<global::app.test.@this> given, actor.context.@this context)
    {
        var tests = new List<global::app.test.@this>();
        foreach (var row in given.Items(context))
            if (await row.Value() is global::app.test.@this test) tests.Add(test);
        var executed = new global::app.type.item.list.@this<global::app.test.@this>(tests, given.Type);
        if (tests.Count == 0) return executed;

        using var semaphore = new SemaphoreSlim((await context.Setting.Get<global::app.test.setting.@this>()).Width);
        await Task.WhenAll(tests.Select(async test =>
        {
            await semaphore.WaitAsync(context.CancellationToken);
            try { await Run(test, context); }
            finally { semaphore.Release(); }
        }));
        if (!ReferenceEquals(given, this))
            foreach (var test in tests) Add(test);
        return executed;
    }

    /// <summary>
    /// The tests under each of <paramref name="roots"/>, in order: every file matching <paramref name="pattern"/>
    /// (its subfolders' too unless <paramref name="subfolder"/> skips them), listed through the path's gate — an
    /// out-of-root root is a prompt or a denial, never a silent empty list, and one that can't be listed is NotFound,
    /// naming it. A file whose built goal is fresh becomes its test as a run takes it; one that isn't (no .pr, a stale
    /// or refused .pr) is a Stale test naming why. No pattern is a test's (<c>*.test.goal</c>), no choice finds the
    /// subfolders' too; a pattern or a choice that didn't resolve is its own answer. A folder the listing didn't go into
    /// is named in the run's report.
    /// </summary>
    public async Task<data.@this> Discover(System.Collections.Generic.IEnumerable<global::app.type.item.path.@this> roots,
        data.@this<global::app.type.item.text.@this>? pattern,
        data.@this<global::app.type.item.choice.@this<global::app.type.item.path.subfolder>>? subfolder,
        actor.context.@this context)
    {
            var match = pattern is null ? "*.test.goal" : (await pattern.Value())?.ToString();
            if (pattern is { Success: false }) return pattern;
            var include = subfolder is null || (await subfolder.Value())?.Value == global::app.type.item.path.subfolder.include;
            if (subfolder is { Success: false }) return subfolder;
            var files = new List<global::app.type.item.path.file.@this>();
            foreach (var root in roots)
            {
                var listed = await root.List(match ?? "*.test.goal", include, context);
                if (!listed.Success || listed.Exits) return listed;
                if (listed.Properties["skipped"] is global::app.type.item.list.@this<global::app.type.item.path.@this> skipped)
                    Report.Skip(skipped.Items());
                if (await listed.Value() is global::app.type.item.list.@this list)
                    foreach (var row in list.Items(context))
                        // .test.goal files resolve only under the file scheme; another scheme is skipped
                        if (await row.Value<global::app.type.item.path.@this>() is global::app.type.item.path.file.@this file)
                            files.Add(file);
            }
            // each file made its test as many at once as a run runs tests (each writes nothing shared), the tests
            // kept in the listing's order
            using var gate = new SemaphoreSlim((await context.Setting.Get<global::app.test.setting.@this>()).Width);
            var tests = await Task.WhenAll(files.Select(async file =>
            {
                await gate.WaitAsync(context.CancellationToken);
                try { return new data.@this("", await Of(file, context), context: context); }
                finally { gate.Release(); }
            }));
            return (data.@this)context.Ok<global::app.type.item.list.@this<global::app.test.@this>>(
                new global::app.type.item.list.@this<global::app.test.@this>(tests.ToList(),
                    context.App.type.list[typeof(global::app.type.item.list.@this<global::app.test.@this>)]));
    }

    // The test a .test.goal file is: its goal read first (even with no .pr the source names the test), then
    // its built .pr — fresh (the same hash) is the test as a run takes it; anything else is Stale, saying why.
    private async Task<global::app.test.@this> Of(global::app.type.item.path.file.@this file, actor.context.@this context)
    {
        var goalRead = await file.Read(context);
        var goalContent = goalRead.Success ? await goalRead.Value() : null;
        if (!goalRead.Success)
            return Stale(new global::app.goal.@this(context.App.type.list) { Path = file }, "the goal file didn't read", goalRead.Error);
        var source = goalContent as global::app.goal.@this
            ?? global::app.goal.@this.Parse(goalContent?.ToString() ?? "", file, context)
            ?? new global::app.goal.@this(context.App.type.list) { Path = file };

        if (source.Pr is not global::app.type.item.path.file.@this pr) return Stale(source, "no .pr derivable from goal source");
        var prExists = await pr.Exists(context);
        if (!prExists.Success || !await prExists.ToBooleanAsync()) return Stale(source, "no .pr");

        // The .pr lands as a file reference; its value is what its format (.pr → goal) decodes. A .pr the reader
        // refuses (an old format names itself: PrFormatOutdated) is a test that could not load, never an
        // aborted discovery.
        var prRead = await pr.Read(context);
        if (!prRead.Success) return Stale(source, "the .pr didn't read", prRead.Error);
        global::app.goal.@this? goal;
        try { goal = (await prRead.Value()) as global::app.goal.@this; }
        catch (global::app.error.AppException refused) { return Stale(source, "the .pr didn't read", refused.Error); }
        if (goal == null) return Stale(source, "the .pr didn't read", prRead.Error);
        if (!string.Equals(source.Hash, goal.Hash, StringComparison.OrdinalIgnoreCase)) return Stale(source, "rebuild needed");
        // the same words, but the saved code must still hold against today's catalogue (the build's own judgement), its
        // sub-goals' too
        if (await goal.Invalid(context) is { } invalid) return Stale(source, "rebuild needed", invalid);

        return await global::app.test.@this.From(goal, context);

        // a test that could not load: why, in words, and the error that says so, whole
        global::app.test.@this Stale(global::app.goal.@this goal, string reason, global::app.error.@this? error = null)
        {
            var test = new global::app.test.@this(context.App.type.list) { Goal = goal, StatusReason = reason };
            test.Complete(Status.Stale, error);
            return test;
        }
    }

    // One test: this run's coverage takes in the goals it reaches (a site that never runs still shows); a test
    // that isn't Ready is recorded, not run; a Ready one runs itself in an App of its own, made by the asker's actor
    // and rooted at this one's folder (the .pr files' root-relative paths resolve as they were built), testing it (its
    // session open) — the App lives exactly as long as the run, and no longer than its caller.
    private async Task Run(global::app.test.@this test, actor.context.@this context)
    {
        foreach (var goal in test.Reach) Report.Coverage.Add(goal);
        if (test.Status == Status.Ready)
        {
            await using var app = new global::app.@this(_app.filesystem.root, context.Actor!);
            var testing = (global::app.test.node.@this)app.type.list[typeof(global::app.test.node.@this)].Empty(app.actor.list.System.Context);
            app.test = testing;
            await testing.list.Open(test);
            await test.Start(app, context);
            Report.Coverage.Merge(testing.list.Report.Coverage);
        }
    }

}
