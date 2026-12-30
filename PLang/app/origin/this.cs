namespace app.origin;

/// <summary>
/// What an app is made from — the code (an app the command line, a host or a test makes), an actor (a sub app one of
/// its actors made), or a request to a web server, which is over an actor of the server's app. Each of the app's lists is a layer over what its origin answers; the code is the bottom, with
/// nothing under it. The app asks its origin once for each part as it is born, and its layers ask it for what goes
/// below them.
/// </summary>
internal interface @this
{
    /// <summary>The app's life: the code's own; an actor's, ending with the actor's.</summary>
    System.Threading.CancellationTokenSource Shutdown();

    /// <summary>The app's disk, holding <paramref name="folder"/> as what <c>/</c> is, and its stores where this origin
    /// says: the code's app may be anywhere, its stores where its maker put them; a sub app is made in its maker's folder
    /// or under it (anywhere else is refused), its stores in its own folder's <c>.data</c>.</summary>
    global::app.type.item.path.file.filesystem.@this Filesystem(global::app.type.item.path.file.@this folder);

    /// <summary>Whether the app's System and User are born with the console's standard channels (an input that reads as
    /// EOF): the code, as the app it is made for was asked to be; an actor, never — a sub app's actors write and read
    /// through its maker's channels (<see cref="Channel"/>).</summary>
    bool Console { get; }

    /// <summary>The channels the app's actors' channels are over: the code, none; an actor, its own — so the app started
    /// under the terminal's owner reads what the user types, and what the app registers stays its own.</summary>
    global::app.channel.list.@this? Channel { get; }

    /// <summary>Registers the channels the app's System and User are born with in <paramref name="channels"/>, over
    /// <see cref="Channel"/>'s: a request, its answer; the code and an actor, none.</summary>
    void Wire(global::app.channel.list.@this channels);

    /// <summary>The settings that answer what the app's don't: the code, none; an actor, its own.</summary>
    global::app.actor.setting.@this? Setting { get; }

    /// <summary>What the app's User is: the code, a user that acts for no one; an actor, what its app's User is, so an app a
    /// request's app makes has the same caller; a request, who asks.</summary>
    global::app.actor.role.@this User { get; }

    /// <summary>Who <c>%Identity%</c> is, asked in <paramref name="context"/>, one of the app's or of an app under it: the
    /// code, who the asker's actor acts for; an actor, what its app's origin answers; a request, its caller, whichever
    /// actor asks.</summary>
    System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context);

    /// <summary>The cache that remembers what <paramref name="app"/>'s checks have seen (a signature's nonce, once): the
    /// code, <paramref name="app"/>'s own; an actor, what its app's origin answers; a request, one that outlives it.</summary>
    global::app.module.cache.ICache Cache(global::app.@this app);

    /// <summary>What the app's run is from its birth, before any setting of its own turns building or testing on: the
    /// code, what its maker says (the command line's run: a build, a test run, else a run); an actor, its own app's — so
    /// every app a testing app's actors make, a chain of them too, keeps its stores in memory, and every app a build makes
    /// serves the build.</summary>
    global::app.Mode Mode { get; }

    /// <summary>The testing of the one test an app made from this origin runs in: the code, none; an actor, its app's
    /// when that is one test's (the test's own app), else the one its app runs in — so every app made inside a test, a
    /// chain of them too, finds the test that holds its in-memory stores, and an app under a run's root or a fixture
    /// (a testing of many tests, or none) finds none.</summary>
    global::app.test.node.@this? Test { get; }

    /// <summary>The command line the process's root was born from, the same for every app under it: the code, its own
    /// (an empty line, a run, for a root a host or a test makes); an actor, its own app's.</summary>
    global::app.module.line.@this Line { get; }

    /// <summary>How deep the app is nested: the code's app is the first (0); an actor's, one under its own app.</summary>
    int Depth { get; }

    /// <summary>The types the app's type list is a layer over: the code's own; an actor's app's.</summary>
    global::app.type.list.@this type { get; }

    /// <summary>The actions the registry of <paramref name="app"/> is a layer over: the code's own, born with
    /// <paramref name="app"/>, which answers for them; an actor's app's.</summary>
    global::app.module.@this Module(global::app.@this app);

    /// <summary>The code providers the app's registry is a layer over: the code, none (its registry is the bottom); an
    /// actor's app's, so a provider its app holds — one registered in-process too — is found in the sub app.</summary>
    global::app.module.code.@this? Code { get; }

    /// <summary>The events the app's actor in <paramref name="role"/> takes in when it loads its own: the code, none; an
    /// actor, its app's actor in that role's (loaded first, it alone) that reach a sub app, each asked
    /// (<c>Sub=none</c> keeps one in its own app), each taken in as the sub app's actor's own.</summary>
    System.Threading.Tasks.ValueTask<IEnumerable<global::app.@event.@this>> @event(global::app.actor.role.@this role);

    /// <summary>The folders <paramref name="app"/> reads its system events from, in order: the code, the
    /// system/event/ of each folder the app's /system/ is (its own then the os's); an actor, the sub app's own only (its maker's came with the events it took in), and
    /// none for a sub app over its maker's folder.</summary>
    IEnumerable<global::app.type.item.path.@this> Events(global::app.@this app);

    /// <summary>The goal at <paramref name="source"/> as <paramref name="app"/> takes it from what it is made from —
    /// the code has none; an actor's app's, while <paramref name="app"/> holds no code of its own and shares its folder.
    /// Null when it takes none.</summary>
    System.Threading.Tasks.Task<global::app.data.@this?> Goal(global::app.type.item.path.@this source, global::app.@this app);

    /// <summary>A module below the app's layer taken out by <paramref name="context"/>: the code takes its own out (for
    /// the sub apps over it too), true or false as it held it; an actor answers its refusal.</summary>
    System.Threading.Tasks.ValueTask<global::app.data.@this<global::app.type.item.@bool.@this>> Remove(global::app.module.@this module, global::app.actor.context.@this context);

    /// <summary>The app <paramref name="path"/> is in, asked of what <paramref name="app"/> is made from when the path is
    /// outside <paramref name="app"/>'s folder: an actor asks its own app the same; the code answers <paramref name="app"/>,
    /// the root, which holds whatever reaches it (another drive, a URL).</summary>
    global::app.@this App(global::app.type.item.path.@this path, global::app.@this app);
}
