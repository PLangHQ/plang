using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Reflection;
using app.actor.context;
using app.module.setting;
using app.error;
using app.module;
using app.Utils;
using Goal = app.goal.@this;

namespace app;

/// <summary>
/// Main runtime for PLang App.
/// Executes goals and manages the execution lifecycle.
/// Self-contained: owns all app-level state (environment, culture, shutdown, key-value store).
/// </summary>
public sealed partial class @this : global::app.type.item.@this, IAsyncDisposable, global::app.type.item.setting.ISetting<global::app.setting.@this>,
    global::app.type.item.property.IOwner
{
    /// <summary>A structure — it writes what it holds (<see cref="Output"/>).</summary>
    public override bool IsLeaf => false;

    // True while this app is writing itself: met again inside its own write (the asker's memory holds the app), it is
    // written by its name.
    private readonly System.Threading.AsyncLocal<bool> _writing = new();

    /// <summary>
    /// The app writes what it holds, as its tags say: on the wire ([Out]) its goals, types, actors, errors, tests,
    /// shortcuts, modules, store and parent, and its identity (id, created, updated, version); at rest ([Store]) its
    /// identity; in a dump also the asker's memory (<c>variable</c>, [Debug]). Met again inside its own write it is a
    /// back-reference, written by its name. The C# plumbing carries no tag and is never written.
    /// </summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (_writing.Value)
        {
            await (await Name(writer.Context)).Output(writer);
            return;
        }
        _writing.Value = true;
        try { await base.Write(writer); }
        finally { _writing.Value = false; }
    }

    /// <summary>What finds the app: its name, as <paramref name="context"/>'s settings have it.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.type.item.@this?> Key(global::app.actor.context.@this context)
        => await Name(context);

    /// <summary>What a program adds to the app (<c>%!app.property["home"]%</c>, <c>%!app.home%</c>) — kept for the app's
    /// life, and in its snapshot.</summary>
    [Store, global::app.Snapshot, global::app.LlmBuilder]
    public global::app.type.item.property.list.@this property { get; private set; }

    /// <summary>The one root: a copy of the app is the app.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    // The app's life: bounded by its caller's, when an actor made it.
    private readonly CancellationTokenSource _shutdownCts;

    /// <summary>What the app is made from — the code or an actor: each of its lists is a layer over what it answers.</summary>
    internal global::app.origin.@this origin { get; }

    /// <summary>Whether the app holds code of its own: its layers hold types or modules it loaded.</summary>
    internal bool HasCode => type.list.HasOwn || module.HasOwn;
    private bool _disposed;

    /// <summary>How deep the app is nested, as its origin answers at its birth: the code's app is 0, a sub app one
    /// under its maker's. A sub app deeper than <see cref="MaxDepth"/> is refused before anything of it is made.</summary>
    internal int Depth { get; }

    /// <summary>The deepest a sub app is made: a test's app and a resume or two are real nesting; past this a
    /// program is making apps without end (a run that resumes itself), refused before the thread's stack gives out in
    /// the walks down the makers — near 380 apps on an 8 MB stack, so near 47 on Windows' 1 MB main thread.</summary>
    internal const int MaxDepth = 16;

    private global::app.service.list.@this? _services;

    /// <summary>
    /// Unique identifier for this app. Loaded from app.pr, or generated on first run.
    /// </summary>
    [global::app.Store, global::app.Out]
    public string Id { get; internal set; }

    /// <summary>
    /// The app's name as <paramref name="context"/>'s settings have it (<c>%!app.setting.name%</c>), else its
    /// folder's name — <c>%!app.name%</c> answers as its asker.
    /// </summary>
    [global::app.LlmBuilder]
    public async System.Threading.Tasks.ValueTask<global::app.type.item.text.@this> Name(global::app.actor.context.@this context)
        => (await context.Setting.Get<global::app.setting.@this>()).Name ?? _folder.Name.ToString();

    // The app's folder, as its maker named it: its name is what the app goes by until a setting names it.
    private readonly global::app.type.item.path.file.@this _folder;

    /// <summary>
    /// When the app was first created — its identity's, else this run's start (an app with no identity yet is
    /// being created now).
    /// </summary>
    [global::app.Store, global::app.Out, global::app.LlmBuilder]
    public global::app.type.item.datetime.@this Created { get; internal set; }

    /// <summary>
    /// When the app's identity last changed — read from app.pr, else this run's start (an identity created now).
    /// </summary>
    [global::app.Store, global::app.Out, global::app.LlmBuilder]
    public global::app.type.item.datetime.@this Updated { get; internal set; }

    /// <summary>
    /// Version of the builder used.
    /// </summary>
    [global::app.Store, global::app.Out]
    public string? Version { get; internal set; }

    /// <summary>
    /// The environment the app runs in ("production", "development") as <paramref name="context"/>'s settings
    /// have it (<c>%!app.setting.environment%</c>) — <c>%!app.environment%</c> answers as its asker.
    /// </summary>
    [global::app.LlmBuilder]
    public async System.Threading.Tasks.ValueTask<global::app.type.item.text.@this> Environment(global::app.actor.context.@this context)
        => (await context.Setting.Get<global::app.setting.@this>()).Environment;

    /// <summary>The calls of <paramref name="context"/> — <c>%!app.call%</c> answers as its asker.</summary>
    [global::app.LlmBuilder]
    public global::app.call.list.@this call(global::app.actor.context.@this context) => context.call;

    /// <summary>The trace of <paramref name="context"/>'s run — <c>%!app.trace%</c> answers as its asker.</summary>
    [global::app.LlmBuilder]
    public global::app.actor.context.trace.@this trace(global::app.actor.context.@this context) => context.Trace;

    /// <summary>What the asker's last action answered — its memory's <c>!data</c>; <c>%!app.data%</c> answers as its
    /// asker.</summary>
    [global::app.LlmBuilder]
    public global::app.data.@this? data(global::app.actor.context.@this context) => context.Variable.Peek("!data");

    /// <summary>The events of <paramref name="context"/>'s actor — <c>%!app.event%</c> answers as its asker, loaded first:
    /// its system events, what its maker's actor of its role had bound when they first loaded, and what it bound.</summary>
    [global::app.LlmBuilder]
    public async System.Threading.Tasks.ValueTask<global::app.@event.list.@this> @event(global::app.actor.context.@this context)
    {
        await context.Actor!.@event.Loaded();
        return context.Actor!.@event;
    }

    /// <summary>The channels of <paramref name="context"/>'s actor — <c>%!app.channel%</c> answers as its asker, as
    /// <c>%!app.event%</c> does: <c>%!app.channel.setting.format%</c> is that actor's channels' format.</summary>
    [global::app.LlmBuilder]
    public global::app.channel.list.@this channel(global::app.actor.context.@this context) => context.Actor!.Channel;

    /// <summary>
    /// When the app was started.
    /// </summary>
    [global::app.LlmBuilder]
    public global::app.type.item.datetime.@this StartedAt { get; }

    /// <summary>
    /// How long the app has been running.
    /// </summary>
    [global::app.LlmBuilder]
    public global::app.type.item.duration.@this Uptime
        => global::app.type.item.duration.@this.Create(DateTimeOffset.UtcNow - StartedAt.Value, actor.list.System.Context)!;

    /// <summary>
    /// Cancellation token for graceful shutdown — a handle, never written with the app.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public CancellationToken ShutdownToken => _shutdownCts.Token;

    /// <summary>
    /// The app's module — <c>%!app.module%</c>: an empty module whose <c>list</c> is every module the app loads,
    /// registering their actions; <c>Get(name)</c> is one module as a result.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.module.@this module { get; }

    /// <summary>
    /// Type-keyed provider registry for pluggable module implementations.
    /// Modules define provider interfaces, register defaults, PLang developers override via DLL.
    /// </summary>
    [global::app.Snapshot]
    public AppCode Code { get; }

    /// <summary>
    /// The app's goals — <c>%!app.goal%</c>, the running one: its <c>list</c> is the goals read so far (and the
    /// reading: every goal through <c>All()</c>, the goal a call names through <c>Find</c>),
    /// <c>Get(address)</c> is one goal as a result, <c>current</c> the running one, <c>type</c> the goal type.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.type.node.current.@this<Goal, global::app.goal.list.@this> goal { get; }

    /// <summary>
    /// The disk — what a file path's verbs reach once their gate has passed, and the app's folders as paths:
    /// <c>%!app.filesystem.root%</c> (what <c>/</c> is) and <c>%!app.filesystem.os%</c> (the runtime's os folder). A
    /// context reads and writes through its own (<c>context.Filesystem</c>): this one, or the overlay a build checks
    /// its goals over.
    /// </summary>
    [global::app.LlmBuilder, System.Text.Json.Serialization.JsonIgnore]
    public global::app.type.item.path.file.filesystem.@this filesystem { get; }

    /// <summary>The app <paramref name="path"/> is in: this one when it is in its folder (its stores included), else the
    /// app its origin answers, up to the root, which answers for whatever reaches it (another drive, a URL). Each app
    /// answers for its own folder, the nearest first.</summary>
    internal global::app.@this App(global::app.type.item.path.@this path)
        => path.IsUnder(filesystem.root).Value ? this : origin.App(path, this);

    /// <summary>
    /// The step cache, in memory, made at its first ask (on.cache, the signing nonce): an app that never caches pays for
    /// none.
    /// </summary>
    public ICache Cache => _cache.Value;
    private readonly Lazy<ICache> _cache = new(() => new global::app.module.cache.Memory());

    /// <summary>
    /// The app's store — <c>.data/data.sqlite</c> (in memory while testing, a database of its own). One per
    /// app — actors share it; its owners keep their tables (<c>settings</c>, setup's steps, the LLM cache, …).
    /// Opened by the default store provider at its first use, so an app that never touches it pays for no file, and a
    /// provider loaded before then is the one it keeps.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.store.@this store => _store.Value;
    private readonly Lazy<global::app.store.@this> _store;

    /// <summary>
    /// The app's debugger — <c>%!app.debug%</c>: null on a plain run; there when the run debugs, its setting at
    /// <c>%!app.debug.setting%</c>. Presence is the enable signal — there is no IsEnabled.
    /// </summary>
    [global::app.LlmBuilder]
    public Debug? debug { get; set; }

    /// <summary>
    /// The app's testing — <c>%!app.test%</c>: null on a plain run, made by the first write on it and then on. Its
    /// <c>list</c> is the run's tests (with the run's setting, report and session), <c>Get(address)</c> is one test as a
    /// result, <c>current</c> the test the asker is running.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.test.node.@this? test { get; set; }

    /// <summary>
    /// The app's errors — <c>%!app.error%</c>, the one in play: <c>current</c> is the error in play (the asker's call
    /// stack's, not yet handled), <c>list</c> every error on the asker's call stack, handled or not.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.type.node.current.@this<global::app.error.@this, global::app.error.list.@this> error { get; }

    /// <summary>
    /// The app's variables — <c>%!app.variable%</c>, the asker's memory (navigation's context): <c>.user</c> one
    /// variable in it. C# has no asker here: it uses <c>context.Variable</c>, and <c>app.variable.list</c> says so.
    /// </summary>
    [global::app.LlmBuilder, global::app.DebugAttribute]
    public global::app.type.node.@this<global::app.type.item.variable.@this, global::app.type.item.list.@this<global::app.type.item.variable.@this>> variable{ get; }

    /// <summary>
    /// The app's shortcuts — <c>%!app.shortcut%</c>: its <c>list</c> is the app's shortcuts, each a goal under a
    /// <c>shortcut/</c> folder named by its file, read once at the first ask. <c>%!goal%</c> reads the shortcut named
    /// <c>goal</c> when there is one, before the app's member of that name.
    /// </summary>
    [global::app.Out]
    public global::app.type.node.@this<global::app.shortcut.@this, global::app.shortcut.list.@this> shortcut { get; }

    /// <summary>
    /// The app's build — <c>%!app.build%</c>: null on a run; there when the run builds, which is then what the app
    /// starts. When present, actors use in-memory datasources.
    /// </summary>
    [global::app.LlmBuilder]
    public global::app.module.build.@this? build { get; set; }

    /// <summary>What this App is doing — derived from what it holds: building when its build is on, testing when its
    /// testing is on, otherwise what it was born in, its origin's (the command line's run for a root; the app that made
    /// it for a sub app). Not a stored field, so there is no second truth. Test here means the app is in a test run (its
    /// stores in memory, its signing a test's), which an app made by a testing one is too; whether the app runs the
    /// test runner or the builder itself is a different question, its own <c>test.enabled</c> or <c>build</c>, which
    /// only <see cref="Start"/> asks.</summary>
    public global::app.type.item.choice.@this<global::app.Mode> Mode
        => build is { Enabled.Value: true } ? global::app.Mode.Build
         : test is { Enabled.Value: true } ? global::app.Mode.Test
         : origin.Mode;

    /// <summary>
    /// The type system — <c>%!app.type%</c>: its <c>list</c> is the app's types (the lookups by name, C# class,
    /// identity, MIME and extension, and the kinds), <c>Get(name)</c> is one type as a result. A file format is a
    /// kind of the type that reads it.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.type.node.root.@this type { get; }

    /// <summary>The app that started this plang — <c>%!app.parent%</c>: its goals are called like this app's
    /// (<c>call goal Claude in %!app.parent%</c>), and run there.</summary>
    [global::app.LlmBuilder, global::app.Out]
    public global::app.parent.@this parent { get; }

    /// <summary>
    /// The app's actors — <c>%!app.actor%</c>, the one the asker acts as: its <c>list</c> is the app's two actors,
    /// System and User; <c>Get(name)</c> is one as a result, <c>current</c> the one the asker acts as.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Snapshot]
    public global::app.type.node.current.@this<global::app.actor.@this, global::app.actor.list.@this> actor { get; }

    // The types a step and an action start through — the type list's own entries, held because every start reaches
    // their events and a walk of the list copies it. Not a second store: a type's name can't be registered twice, so
    // these can't drift.
    internal global::app.type.@this step { get; }
    internal global::app.type.@this action { get; }

    /// <summary>
    /// Flat per-call Service collection. Each Service is one outbound call's I/O
    /// scope (channels, identity, parent ref) — a service is not an actor.
    /// </summary>
    public global::app.service.list.@this Services => _services ??= new global::app.service.list.@this(this);


    /// <summary>
    /// Requests graceful shutdown.
    /// </summary>
    public void RequestShutdown()
    {
        _shutdownCts.Cancel();
    }

    /// <summary>
    /// App-level "keep alive" collection. Add disposable objects to extend their
    /// lifetime to the app; removed-and-disposed via Remove(x); all entries
    /// disposed on App.DisposeAsync.
    /// </summary>
    public keepalive.@this KeepAlive { get; } = new();

    /// <summary>The app whose folder is <paramref name="folder"/>, made from <paramref name="origin"/>: the code (a root
    /// app, its stores where its maker says, wired as its maker says) or an actor (a sub app, made in that actor's app's
    /// folder or under it, its life ending with the actor's). Each of its lists is a layer over what its origin answers.
    /// An app lives in a folder on the disk: a path that is no disk path (a url) is refused (NotAFolder).</summary>
    internal @this(global::app.type.item.path.@this path, global::app.origin.@this origin)
    {
        if (path is not global::app.type.item.path.file.@this folder)
            throw new global::app.error.AppException(new global::app.error.@this(
                $"an app lives in a folder on the disk: {path} is not one", "NotAFolder", 400));
        this.origin = origin;
        Depth = origin.Depth;
        if (Depth > MaxDepth)
            throw new global::app.error.AppException(new global::app.error.@this(
                $"an app is nested {Depth} deep, past the {MaxDepth} an app may be: a program is making apps without end (a run that resumes itself goes on in an app under the one it resumed in)",
                "AppTooDeep", 508));
        // the app's disk, holding the app's folder as what / is — first, as its origin answers it: a folder a sub app
        // may not be made in is refused before anything of the app is made
        filesystem = origin.Filesystem(folder);
        _shutdownCts = origin.Shutdown();
        Id = Guid.NewGuid().ToString("N")[..12];
        _folder = folder;

        // The types come first: every value is born holding its type from this list, the actors' contexts too — a
        // layer over the types the origin answers.
        type = new(this);
        parent = new(type.list[typeof(global::app.parent.@this)]);
        property = new(type.list[typeof(global::app.type.item.property.list.@this)]);

        StartedAt = new(DateTimeOffset.UtcNow, type.list[typeof(global::app.type.item.datetime.@this)]);
        Created = StartedAt;
        Updated = StartedAt;

        // The system & user actors, each owning a long-lived context. System is the cancellation root; User links
        // to its token.
        actor = new(this);

        // Debug/Build are born on their flag (--debug/--build), not at
        // startup — null = off. Presence is the enable signal (no IsEnabled).
        // the code providers, the built-ins registered at the registry's first use
        // a sub app's, a layer over its maker's
        Code = new AppCode(actor.list.System.Context, origin.Code);
        // the actions, a layer of its own over the ones the origin answers
        module = new(this, origin.Module(this));
        goal = new(this);
        error = new(this);
        variable = new(this);
        shortcut = new(this);
        step = type.list["step"];
        action = type.list["action"];

        // The store: where it lives is decided when it opens — in memory while testing, a database the store names
        // itself (no two apps share one, whatever id they load), else its file in the app's stores' folder.
        _store = new(() =>
        {
            var (provider, error) = Code.Get<global::app.store.code.IStore>();
            if (provider == null) throw new global::app.error.AppException(error!);
            return provider.Open(filesystem.store.Combine("data.sqlite"),
                Mode.Value == global::app.Mode.Test,
                actor.list.System.Context);
        });

    }

    /// <summary>
    /// Wires the console standard streams onto the given actor's Channels under
    /// the well-known names ("output", "error", "input"), with real interactive
    /// stdin as the input source. The interactive CLI (Executor) calls this for
    /// System and User after constructing the App with Wiring.none.
    /// Non-interactive constructions (tests, embedded, the test runner's child
    /// app) are made with Wiring.console, whose input is an EOF sink.
    /// </summary>
    public static void WireDefaultConsoleChannels(global::app.actor.@this actor)
        => WireConsoleChannels(actor, interactiveInput: true);

    /// <summary>
    /// Wires output/error to the console standard streams. The input channel
    /// reads real stdin when <paramref name="interactiveInput"/> is true (the
    /// one terminal owner — the CLI); otherwise it binds <see cref="System.IO.Stream.Null"/>,
    /// a non-blocking EOF source, so a prompt with no registered answerer fails
    /// fast with ChannelEof rather than blocking on the shared process stdin.
    /// </summary>
    public static void WireConsoleChannels(global::app.actor.@this actor, bool interactiveInput)
        => actor.Channel.Wire(interactiveInput);

    /// <summary>
    /// Loads app identity from .build/app.pr. Called at startup.
    /// If no app.pr exists, the app keeps its generated Id; one that can't be read is the answer.
    /// </summary>
    public async Task<data.@this> Load()
    {
        var identity = await Identity();
        if (!identity.Success) return identity;
        // the actors' saved settings, read once: after this a setting is built in memory
        await actor.list.User.Setting.Load();
        return identity;
    }

    // The app's identity, from .build/app.pr when there is one — read back through the face Save writes: the
    // content, json, taken as a dict, and the app's [Store] members read from it. An app.pr that can't be
    // read is the app's error, naming the file; the identity is left as it was.
    private async Task<data.@this> Identity()
    {
        var context = actor.list.System.Context!;
        var prPath = global::app.type.item.path.@this.Resolve("/.build/app.pr", context);
        var exists = await prPath.Exists(context);
        if (!exists.Success || (await exists.Value())?.Value != true) return context.Ok();
        // app.pr is the app's identity, not a goal: its raw content. Its value would go through the .pr
        // format's goal reader, which refuses a file that isn't a goal.
        var bytes = await prPath.Bytes(context);
        if (!bytes.Success) return Unreadable(bytes.Error);
        var raw = (await bytes.Value())?.Clr<byte[]>();
        if (raw is not { Length: > 0 } || raw.All(b => b is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t'))
            return context.Ok();
        try
        {
            var decoded = await context.App.type.list.Mime("application/json").Decode(raw, context, "app.pr");
            // app.pr rests as an {item, json} source; reading the identity needs its content, so its value is
            // read — json parses the bytes into the dict the app's [Store] face reads back from.
            if (await decoded.Value() is not global::app.type.item.dict.@this identity || !decoded.Success)
                return Unreadable(decoded.Error ?? new global::app.error.@this("it holds no json object", "NotAnObject", 400));
            ((global::app.type.item.kind.reflection.@this)type.list["item"].kind["*"]!).Read(identity, this, context);
            _stored = true;
            return context.Ok();
        }
        // an identity value its type declines (text that isn't a datetime) is an app.pr that isn't the identity
        catch (global::app.error.DeclinedException declined) { return Unreadable(declined.Error); }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidCastException or InvalidOperationException)
        {
            return Unreadable(global::app.error.@this.FromException(ex));
        }

        // app.pr is not the identity: said as such, why whole as its cause
        data.@this Unreadable(global::app.error.@this? cause) => context.Error(new global::app.error.@this(
            $"{prPath} is not the app's identity", "AppIdentityUnreadable", 400) { list = cause is null ? [] : [cause] });
    }

    // The identity is in .build/app.pr: read from it at startup, or written there since.
    private bool _stored;

    /// <summary>
    /// Saves the app's identity to .build/app.pr when it isn't there yet — the first build creates it. An identity
    /// read from app.pr is never written again because a build ran: app.pr is who the app is, not when it was built.
    /// </summary>
    public async Task<data.@this> Save()
    {
        if (_stored) return actor.list.System.Context!.Ok(this);
        // App says where; the file writes it — .pr is a program file, so its format writes the host's [Store]
        // face. No hard-coded field list (add a [Store] prop → it persists).
        var prPath = global::app.type.item.path.@this.Resolve("/.build/app.pr", actor.list.System.Context!);
        var path = await prPath.Save(actor.list.System.Context!.Ok(new global::app.type.clr.@this<global::app.@this>(this, actor.list.System.Context!)), actor.list.System.Context!);
        if (!path.Success) return path;
        _stored = true;
        return actor.list.System.Context!.Ok(this);
    }

    /// <summary>
    /// Bootstrap: loads app identity, runs what the app holds to run — its build when it has one, the test runner on
    /// <paramref name="goal"/> when it is testing, else the goal <paramref name="goal"/> names (Start when none) — and
    /// shows a failed run once, through <c>/system/error/Show</c>.
    /// </summary>
    public async Task<data.@this> Start(global::app.type.item.text.@this? goal = null)
    {
        var result = await Launch(goal);
        await Settle();
        return result.Success ? result : await Show(result);
    }

    // The run ends when its tasks do: every actor's still running, and the ones they start — cancelled with their
    // actor; a task that fails after the goal returned reports itself.
    private async Task Settle()
    {
        while (actor.list.Items().Any(each => each.Task.list.Any()))
            foreach (var each in actor.list.Items()) await each.Task.Wait();
    }

    /// <summary>
    /// Shows a failed run through the plang goal <c>/system/error/Show</c>, the error handed in as
    /// <c>%error%</c> — the run is over, so no frame holds it for <c>%!error%</c>. The failure comes
    /// back marked <c>shown</c>; if Show cannot load or itself fails, it comes back unmarked, for the
    /// process boundary to print as a last resort.
    /// </summary>
    private async Task<data.@this> Show(data.@this failed)
    {
        if (failed.Error is not { } error) return failed;
        var context = actor.list.User.Context;
        var loaded = await goal.Load("/system/error/Show.goal");
        if (!loaded.Success || await loaded.Value() is not Goal show)
        {
            await (debug?.Write($"error show: /system/error/Show could not load — {loaded.Error}", context) ?? Task.CompletedTask);
            return failed;
        }

        data.@this shown;
        await using (context.call.Push(new[] { new data.@this("error", error, context: context) }, await context.call.Setting()))
            shown = await show.Start(context);
        if (shown.Success) failed.Properties.Set("shown", true);
        else await (debug?.Write($"error show: /system/error/Show failed — {shown.Error}", context) ?? Task.CompletedTask);
        return failed;
    }

    private async Task<data.@this> Launch(global::app.type.item.text.@this? named)
    {
        var identity = await Load();
        if (!identity.Success) return identity;

        // the shortcuts are read before anything runs: an app goal that takes a system shortcut's name stops here
        var shortcuts = await shortcut.list.Read();
        if (!shortcuts.Success) return shortcuts;

        // Invariant: every I/O actor must have all three role-channels registered
        // by the entry point before goal execution. Surface a clear error otherwise.
        foreach (var each in actor.list.Items())
        {
            var invariant = each.Channel.Verify();
            if (!invariant.Success) return invariant;
        }

        // Bootstrap runs under System's context; user code runs under User's context (below).
        // Execution flows the actor via its context — there is no global "current actor".
        var context = actor.list.System.Context;

        // an app whose build is on runs it: the PLang builder (an app made while a build runs serves it, and runs its goal)
        if (build is { Enabled.Value: true } building) return await building.Start(context);

        // the goal it runs: its own testing on, the test runner (what it tests is the testing's path), its session opened
        // first; else the .goal named, Start when none (an app made by a testing one runs its goal, testing as its maker
        // is). Loaded through the goal collection, which registers what it loads.
        var user = actor.list.User.Context;
        var name = named?.ToString();
        var testing = test?.Enabled.Value == true;
        if (testing && test!.list.Session is null) await test.list.Open();
        var source = testing ? "/system/test.goal" : "/" + (name ?? "Start").TrimStart('/', '\\');
        if (!source.EndsWith(".goal", StringComparison.OrdinalIgnoreCase)) source += ".goal";
        var loaded = await this.goal.Load(source);
        if (!loaded.Success) return loaded;
        var goal = ((await loaded.Value()) as Goal)!;

        // User code executes under the User actor's context — the app starts running through its on.start: a
        // before that fails or cancels is the answer and the goal doesn't start; every after runs on the result.
        var on = await actor.list.User.@event.On(this);
        var answer = await on.before.Start(this, user);
        var result = answer is { Success: false } or { Handled: true } ? answer : await goal.Start(user, null);
        return await on.after.Start(this, result, user);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        // Cancel shutdown token
        _shutdownCts.Cancel();
        _shutdownCts.Dispose();

        await actor.list.DisposeAsync();

        await Code.DisposeAsync();
        await KeepAlive.DisposeAsync();
        // The store lets its database go; one never asked for holds nothing.
        if (_store.IsValueCreated) _store.Value.Dispose();
        // The step cache lets its entries and their expiry timers go; one never asked for holds nothing.
        if (_cache.IsValueCreated) _cache.Value.Dispose();
    }
}
