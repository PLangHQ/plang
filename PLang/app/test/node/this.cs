namespace app.test.node;

/// <summary>
/// The app's testing — <c>%!app.test%</c>: null on a plain run; made by the first write on it (<c>--test</c>,
/// <c>--test.setting.format=junit</c>), never by a read, and then on. Its tests (<c>%!app.test.list%</c>), the one
/// running (<c>%!app.test.current%</c>) and its setting (<c>%!app.test.setting%</c>) are reached through it.
/// </summary>
public sealed class @this : global::app.type.node.current.@this<global::app.test.@this, global::app.test.list.@this>,
    global::app.type.item.setting.ISetting<global::app.test.setting.@this>
{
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
