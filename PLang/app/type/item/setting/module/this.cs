namespace app.type.item.setting.module;

/// <summary>
/// A module's settings — <c>%!llm.setting%</c>, <c>%!http.setting%</c>: its own options (a module with a setting
/// class of its own derives this, <c>module/llm/setting</c>), and an option any of its actions takes
/// (<c>%!http.setting.timeout%</c>). An action's own settings are the action's (<c>%!llm.query.setting%</c>).
/// </summary>
public class @this : global::app.type.item.setting.@this
{
    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    private const string Registry = "app.module.";
    private const string Own = ".setting";

    /// <summary>A module with no setting class of its own, born holding <paramref name="type"/> — the app's; its path is
    /// the module's through the registry (<c>app.module.http.setting</c>).</summary>
    public @this(string module, global::app.type.@this type) : base(Registry + module + Own, type) { }

    /// <summary>A module's own class — its path is the module's through the registry, then <c>.setting</c>; born holding
    /// its type.</summary>
    protected @this(global::app.type.@this type) : base(type) { }

    /// <summary>The module these settings configure — the path between the registry and <c>.setting</c>.</summary>
    private string Module => Path[Registry.Length..^Own.Length];

    /// <summary>This run's value for an option of the module: one of its own class's, else one any of its
    /// actions takes (<c>set %!http.setting.timeout% = 5</c> → <c>http.setting.timeout</c>, which each of those
    /// actions reads after its own key).</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex,
        object? value, global::app.actor.context.@this context)
    {
        if (Property(key) != null) return await base.Set(key, isIndex, value, context);
        var module = await context.App.module.Get(Module, context);
        if (!module.Success || await module.Value() is not { } catalog
            || !catalog.ActionNames.Any(name => catalog[name]?.Property[key] != null))
            return context.Error(new global::app.error.@this($"module '{Module}' has no option '{key}'", "UnknownSetting", 400));
        await Write(key, value, context);
        return context.Ok(this);
    }
}
