namespace app.module.db.setting.open;

/// <summary>How many databases are open at once — <c>%!db.setting.open%</c>.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The most databases that may be open — <c>%!db.setting.open.max%</c>, a whole number of 1 or more. Not set,
    /// the server's memory alone decides; set, it still does, and no more than this stay open however much is free. One
    /// that is in use is never closed, so there may be more while that many are.</summary>
    [Out, Store] public global::app.type.item.number.@this? Max { get; set; }

    /// <summary>Writes an option for this run; a number that no count can be is refused.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value, global::app.actor.context.@this context)
    {
        var with = await With(key, value, context);
        if (with.Success && with.Peek() is @this { Max: { } max } && !(max.IsKind("long") && max.ToInt64() >= 1))
            return context.Error(new global::app.error.@this(
                $"'{Path}.max' is how many databases may be open: a whole number of 1 or more, not {max}.", "SettingRefused", 400));
        return await base.Set(key, isIndex, value, context);
    }
}
