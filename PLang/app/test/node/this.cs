namespace app.test.node;

/// <summary>
/// The app's testing — <c>%!app.test%</c>: null on a plain run; made by the first write on it (<c>--test</c>,
/// <c>--test.setting.format=junit</c>), never by a read, and then on. Its tests (<c>%!app.test.list%</c>), the one
/// running (<c>%!app.test.current%</c>) and its setting (<c>%!app.test.setting%</c>) are reached through it.
/// </summary>
public sealed class @this : global::app.type.node.current.@this<global::app.test.@this, global::app.test.list.@this>,
    global::app.type.item.setting.ISetting<global::app.test.setting.@this>, System.IDisposable
{
    // This testing's own mark, in the name of every database its apps keep in memory: no other test's reaches them.
    private readonly string _id = System.Guid.NewGuid().ToString("N");
    // The in-memory databases its apps opened, by the file each is kept under, each held open by the first opener's
    // connection until the testing ends: a database in memory lives as long as a connection to it, and an app that opened
    // it may end first.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<global::app.type.item.path.@this, System.Lazy<System.IDisposable>> _held = new();
    // Whether the testing has ended: then it holds no database, and opens none.
    private volatile bool _ended;

    /// <summary>The name of <paramref name="file"/>'s database in memory while this testing runs: the same for every app
    /// in it that keeps its store in that file — apps on one folder share it, as they share <c>.data</c> on disk — and
    /// no other testing's. Its first asker's <paramref name="open"/> holds it open until the testing ends; an open that
    /// fails is not kept, so the next asker opens again. An ended testing refuses: a database opened then would be no
    /// one's to close.</summary>
    internal string Database(global::app.type.item.path.@this file, System.Func<string, System.IDisposable> open)
    {
        if (_ended) throw new global::app.error.AppException(Ended(file));
        var name = $"test-{_id}:{file.Absolute}";
        var held = _held.GetOrAdd(file, _ => new(() => open(name)));
        try
        {
            _ = held.Value;
        }
        catch
        {
            _held.TryRemove(new(file, held));
            throw;
        }
        // ended while it opened: what it opened goes now, as the end let go of the rest
        if (!_ended) return name;
        held.Value.Dispose();
        throw new global::app.error.AppException(Ended(file));
    }

    // The refusal of a database asked of a testing that has ended
    private global::app.error.@this Ended(global::app.type.item.path.@this file)
        => new global::app.error.ServiceError($"the test has ended: its database for '{file}' is gone", "TestEnded", 410);

    /// <summary>The testing ends: the databases its apps kept in memory go with it, and it opens no more.</summary>
    public void Dispose()
    {
        _ended = true;
        foreach (var file in _held.Keys)
            if (_held.TryRemove(file, out var held) && held.IsValueCreated) held.Value.Dispose();
    }

    /// <summary>The testing of the asker's app, made by a write on it (the type's empty value: its type, its
    /// asker).</summary>
    public @this(global::app.type.@this type, global::app.actor.context.@this context) : this(context.App) { }

    private @this(global::app.@this app) : base(app) { }

    /// <summary>Whether the app is testing: made means wanted, so on until a write turns it off
    /// (<c>--test.enabled=false</c>).</summary>
    [global::app.LlmBuilder, global::app.Out] public global::app.type.item.@bool.@this Enabled { get; set; } = true;

    /// <summary>A new testing for another holder: what one holds (its tests, its report) is its own app's alone.</summary>
    public override global::app.type.item.@this Copy() => new @this(_app);

    /// <summary>One step by dot: its own members (<c>enabled</c>) first, then the node's; its tests
    /// (<c>%!app.test.list%</c>) found under what's tested by the first read.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        if (string.Equals(key, "list", System.StringComparison.OrdinalIgnoreCase) && await list.Find() is { Success: false } refused)
            return refused;
        return await Member(parent, key) ?? await base.Get(parent, key);
    }

    /// <summary>A write on its tests hands the list what's tested (<c>--test.list=["module/math"]</c>); any other is the
    /// item's.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value,
        global::app.actor.context.@this context)
        => !isIndex && string.Equals(key, "list", System.StringComparison.OrdinalIgnoreCase)
            ? await list.Set(value, context) is { Success: false } refused ? refused : context.Ok(this)
            : await base.Set(key, isIndex, value, context);
}
