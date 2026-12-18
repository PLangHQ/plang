namespace app.module.build.setting;

/// <summary>
/// The build module's own settings — <c>%!build.setting.cache%</c>, <c>%!build.setting.files%</c>: what the builder reads.
/// <c>--build.setting.…</c> is this run's values for them.
/// </summary>
public sealed class @this : global::app.type.item.setting.module.@this, global::app.type.item.setting.IMode
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    string global::app.type.item.setting.IMode.Word => "build";

    // a value given to --build is one of its options
    string global::app.type.item.setting.IMode.Meant(global::app.type.item.@this value, global::app.actor.setting.@this store)
        => $"Its settings are --{store.Address(typeof(@this), "<option>")}=value.";

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>Whether the builder's LLM answers kept from before are used — used, unless
    /// <c>--build.setting.cache=skip</c> skips them.</summary>
    [Out, Store] public global::app.type.item.choice.@this<global::app.module.cache.type.cache> Cache { get; set; }
        = global::app.module.cache.type.cache.use;

    /// <summary>The files to build, in order — every goal when empty. A native plang list: each row lifts
    /// to a path at its reader's door (<c>row.Value&lt;path&gt;()</c>).
    /// <c>--build.setting.files=test.goal</c> or <c>--build.setting.files=["test.goal","run.goal"]</c>.</summary>
    [Out, Store] public global::app.type.item.list.@this Files { get; set; }
}
