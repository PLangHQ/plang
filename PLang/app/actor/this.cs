using app;
using app.module.setting;
using app.module.identity;
using app.module.identity.code;

namespace app.actor;

/// <summary>
/// Represents an actor in the system with its own context and IO channels. In a snapshot it is written whole where it
/// lives, the app's actors (its property and its context), and anywhere else by its name.
/// </summary>
[global::app.Attributes.PlangType("actor")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, IAsyncDisposable,
    global::app.type.item.IMatch<@this>, global::app.type.item.ICurrent<@this>, global::app.type.item.ILoad<@this>,
    global::app.type.item.IList<@this, global::app.actor.list.@this>, global::app.origin.@this,
    global::app.type.item.property.IOwner
{
    /// <summary>An actor is live — its context, its channels, its tasks: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    private readonly CancellationTokenSource _cts;

    /// <summary>What a program adds to the actor — kept as long as the actor lives, and in a snapshot.</summary>
    [Store, global::app.Snapshot, global::app.LlmBuilder]
    public global::app.type.item.property.list.@this property { get; private set; }

    /// <summary>A key names this actor by its name — <c>system</c>, <c>user</c>; case is not the program's to get right.</summary>
    public ValueTask<@this?> Match(string key)
        => ValueTask.FromResult(string.Equals(Name, key, StringComparison.OrdinalIgnoreCase) ? this : null);

    /// <summary>The actor the asker acts as.</summary>
    public static @this? Current(global::app.actor.context.@this context) => context.Actor;

    /// <summary>The app's actors: System and User.</summary>
    public static global::app.actor.list.@this List(global::app.@this app) => new(app);

    /// <summary>
    /// Name of the actor ("System" or "User") — the name its role goes by.
    /// </summary>
    [global::app.LlmBuilder]
    public string Name => Role.Name;

    /// <summary>What this actor is in its app — the system or a user: its name, and what it stands on the app's
    /// folders.</summary>
    internal role.@this Role { get; }

    /// <summary>The events this actor bound, and each item's moments for it — reached by plang only as the asker's,
    /// <c>%!app.event%</c>: a goal run as another actor never sees them. A snapshot keeps the ones a program bound.</summary>
    [global::app.Snapshot]
    internal global::app.@event.list.@this @event { get; }

    /// <summary>An actor written alone, in every view, is its name — what a program reads an actor by; its context,
    /// channels and permissions are its own, never written with it.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.String(Name);
        return default;
    }

    /// <summary>What finds an actor: its name, which its role goes by in every app.</summary>
    internal override System.Threading.Tasks.ValueTask<global::app.type.item.@this?> Key(global::app.actor.context.@this context)
        => new(new global::app.type.item.text.@this(Name, context.App.type.list[typeof(global::app.type.item.text.@this)]));

    /// <summary>
    /// The PLang execution context owned by this actor.
    /// </summary>
    [global::app.LlmBuilder, global::app.Snapshot]
    public context.@this Context { get; }

    /// <summary>The actor's consent — <c>Ask</c>, a question it answers itself, y or n. Access is the app's, never the
    /// actor's (<c>give permission</c>). Made by its first asker.</summary>
    public permission.@this Permission => _permission ??= new();
    private permission.@this? _permission;

    private readonly global::app.channel.list.@this _channels;

    /// <summary>
    /// Named channels owned by this actor. Goal-channel recursion isolation lives
    /// on <see cref="channel.type.goal.@this.IsExecuting"/> — the registry's <c>Get</c>
    /// treats an executing goal-channel as not-found.
    /// </summary>
    [global::app.LlmBuilder]
    public global::app.channel.list.@this Channel => _channels;

    // the tasks, made when first asked; the first made is the one kept (it lists what runs)
    private global::app.task.list.@this? _tasks;

    /// <summary>The tasks this actor runs — the goal calls made in parallel on it, each listed while it runs.</summary>
    [global::app.LlmBuilder]
    public global::app.task.list.@this Task
        => _tasks ?? System.Threading.LazyInitializer.EnsureInitialized(ref _tasks, () => new(this));

    /// <summary>
    /// Back-reference to the app.
    /// </summary>
    public app.@this App { get; }

    /// <summary>
    /// Cancellation token for this actor. Cancel this to stop the actor and all its children.
    /// System is the root — cancelling System cascades to User and Service.
    /// User/Service can be cancelled independently.
    /// </summary>
    public CancellationToken CancellationToken => _cts.Token;

    /// <summary>
    /// Who this actor acts for (<c>%!user.identity%</c>; the System's is <c>%MyIdentity%</c>), asked each time in
    /// <paramref name="context"/>, its role answering: the system's is the app's identity, the identity code's answer; a
    /// user's is who asks, none when nobody is known, never the app's. A program reads it and never writes it.
    /// </summary>
    [global::app.LlmBuilder]
    public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context)
        => Role.Identity(context);

    // the system actor, whose settings answer what this one's don't; none for the system itself
    private readonly @this? _system;
    private global::app.actor.setting.@this? _setting;

    /// <summary>This actor's settings — the root its contexts' layers chain to; the user's falls back
    /// to the system's (<c>app.actor.list.System.Setting</c>), and the system's to those the app's origin answers (its
    /// maker's, for a sub app). Made when first asked; the first made is the one kept (it holds the settings'
    /// store).</summary>
    public global::app.actor.setting.@this Setting
        => _setting ?? System.Threading.LazyInitializer.EnsureInitialized(ref _setting, () => new(this, _system?.Setting ?? App.origin.Setting));

    /// <param name="system">The system actor, whose settings answer what this one's don't — given for the user.</param>
    /// <param name="role">What the actor is in its app: the system or a user.</param>
    /// <param name="console">Whether this actor's channels begin as the console's standard ones, wired when first used.</param>
    /// <param name="under">The channels this actor's are over — its app's maker's actor's — when there are any.</param>
    internal @this(role.@this role, app.@this app, CancellationToken parentToken = default, @this? system = null, bool console = false,
        global::app.channel.list.@this? under = null)
        : base(app.type.list[typeof(@this)])
    {
        Role = role;
        App = app;
        property = new(app.type.list[typeof(global::app.type.item.property.list.@this)]);
        _system = system;
        _cts = parentToken == default
            ? new CancellationTokenSource()
            : CancellationTokenSource.CreateLinkedTokenSource(parentToken);
        Context = new context.@this(app, this, parentToken: _cts.Token);
        _channels = new global::app.channel.list.@this(app, this, console, under);
        app.origin.Wire(_channels);
        @event = new(this, app.type.list[typeof(global::app.@event.list.@this)]);
        // %MyIdentity% and %Identity% are not set here: the memory asks them at each read (variable.list), so an actor
        // born at any time has them at once and no set, nor anything bound to one, runs.
    }

    // As what a sub app is made from: the actor answers each part from its own app, the sub app's life ends with its
    // own, and the sub app is who it is.

    System.Threading.CancellationTokenSource global::app.origin.@this.Shutdown()
        => CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);

    // a sub app is made in its app's folder or under it, never in a stores folder or under it, whichever app's (its
    // app's, a neighbour's, the root's): what that app keeps there would be the sub app's own files, and its stores
    // could be the sub app's. The folder is judged where it lands, so a link to one is one.
    global::app.type.item.path.file.filesystem.@this global::app.origin.@this.Filesystem(global::app.type.item.path.file.@this folder)
    {
        var filesystem = new global::app.type.item.path.file.filesystem.@this(folder, App.filesystem);
        if (!filesystem.root.IsUnder(App.filesystem.root).Value)
            throw new global::app.error.AppException(new global::app.error.@this(
                $"a sub app is made in its maker's folder or under it: {filesystem.root.Absolute} is not in {App.filesystem.root.Absolute}",
                "OutsideItsMaker", 400));
        if (filesystem.root.IsStore(App.filesystem))
            throw new global::app.error.AppException(new global::app.error.@this(
                $"an app is never in a folder named {(global::app.store.@this.Folder)}, where plang keeps an app's stores: {filesystem.root.Absolute} is in one — rename that folder, or move the app out of it",
                "OutsideItsMaker", 400));
        return filesystem;
    }

    // a sub app's actors wire no console of their own: they write and read through this actor's channels
    bool global::app.origin.@this.Console => false;

    global::app.channel.list.@this? global::app.origin.@this.Channel => _channels;

    void global::app.origin.@this.Wire(global::app.channel.list.@this channels) { }

    global::app.actor.setting.@this? global::app.origin.@this.Setting => Setting;

    // the caller of its app is the sub app's too
    role.@this global::app.origin.@this.User => App.origin.User;

    System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> global::app.origin.@this.Identity(global::app.actor.context.@this context)
        => App.origin.Identity(context);

    global::app.module.cache.ICache global::app.origin.@this.Cache(global::app.@this app) => App.origin.Cache(app);

    global::app.Mode global::app.origin.@this.Mode => App.Mode.Value;

    // its app's testing when that is one test's (its session holds that test: test.list.Open(test), one app per test), else
    // the one its app runs in; a testing that holds many tests or none (a run's root, a fixture) is no test's
    global::app.test.node.@this? global::app.origin.@this.Test
        => App.test is { list.Session.Test: not null } testing ? testing : App.origin.Test;

    global::app.module.line.@this global::app.origin.@this.Line => App.origin.Line;

    global::app.type.list.@this global::app.origin.@this.type => App.type.list;

    global::app.module.@this global::app.origin.@this.Module(global::app.@this app) => App.module;

    global::app.module.code.@this? global::app.origin.@this.Code => App.Code;

    // this app's actor in the role, its events loaded first: the ones that reach a sub app, each asked, are what the sub
    // app's actor of that role takes in
    async ValueTask<IEnumerable<global::app.@event.@this>> global::app.origin.@this.@event(global::app.actor.role.@this role)
    {
        var actor = role.In(App.actor.list);
        await actor.@event.Loaded();
        return actor.@event.Items().Where(@event => @event.IsInheritable).ToList();
    }

    // a sub app reads only its own system/event/: its maker's system events came with the events it took in. A sub app
    // over its maker's folder has none of its own — the folder's files are the maker's, already run there; read again
    // they would bind twice
    IEnumerable<global::app.type.item.path.@this> global::app.origin.@this.Events(global::app.@this app)
        => app.filesystem.root.Equals(App.filesystem.root)
            ? [] : [app.filesystem.root.Combine("system").Combine("event")];

    int global::app.origin.@this.Depth => App.Depth + 1;

    // its app's goals are the sub app's while the sub app holds no code of its own (a goal is bound to its modules and
    // types when it is read, so a goal its app reads reaches only its app's) and shares its folder (a .pr is then the same
    // file in both)
    async Task<global::app.data.@this?> global::app.origin.@this.Goal(global::app.type.item.path.@this source, global::app.@this app)
        => app.HasCode || !app.filesystem.root.Equals(App.filesystem.root) ? null : await App.goal.list.Load(source);

    System.Threading.Tasks.ValueTask<global::app.data.@this<global::app.type.item.@bool.@this>> global::app.origin.@this.Remove(global::app.module.@this module, global::app.actor.context.@this context)
        => new(context.Error<global::app.type.item.@bool.@this>(new global::app.error.@this($"the module '{module.Name}' is shared with the "
            + $"app that made this one: a sub app takes out only its own modules", "ModuleShared", 400)));

    // a path outside the sub app's folder is in its own app's, or further up: its app answers for itself
    global::app.@this global::app.origin.@this.App(global::app.type.item.path.@this path, global::app.@this app) => App.App(path);

    /// <summary>
    /// Cancels this actor. If System, cascades to User and Service.
    /// </summary>
    public void Cancel() => _cts.Cancel();

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _cts.Dispose();
        Context.Dispose();
        await _channels.DisposeAsync();
        // the settings' store, when this actor's settings are the chain's root that made it
        _setting?.Dispose();
    }
}
