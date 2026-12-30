namespace app.module.db.setting;

/// <summary>How a database is used — <c>%!db.setting%</c>. A database reads here what it knows of, and says it in its own
/// way.</summary>
public sealed class @this : global::app.type.item.setting.module.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>How safely a save is written: <c>normal</c>, where a power cut can lose the last ones and never harms the
    /// database, or <c>full</c>, where each waits for the disk. It holds from the next save on.</summary>
    [Out, Store] public global::app.type.item.choice.@this<Synchronous> Synchronous { get; set; } = setting.Synchronous.normal;

    /// <summary>How many databases are open at once — <c>%!db.setting.open%</c>.</summary>
    [Out, Store] public open.@this Open { get; set; }

    /// <summary>Writes an option for this run. How many are open is written whole as each of its own is, so what it refuses is
    /// refused there too.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value, global::app.actor.context.@this context)
    {
        if (!key.Equals(nameof(Open), StringComparison.OrdinalIgnoreCase)
            || (value is global::app.data.@this given ? await given.Value() : value) is not dict options) return await base.Set(key, isIndex, value, context);
        var written = await Open.Set(options, context);
        return written.Success ? context.Ok(this) : written;
    }
}

/// <summary>How safely a save is written.</summary>
[global::app.Attributes.PlangType("synchronous"), global::app.Attributes.Choice]
public enum Synchronous { normal, full }
