using System.Text.Json.Serialization;

namespace app.goal.step;

// The step at the build's walk over a scratch store (goal.step.list.Scope).
public sealed partial class @this
{
    private global::app.type.property.list.@this _typed = new();
    /// <summary>The variables the step's words name that the build knows the type of where the step
    /// reads them — known before one of its actions runs (a variable the step only writes is not read
    /// by it). Left by the walk; empty until then. Build-time only.</summary>
    [JsonIgnore, LlmBuilder]
    public global::app.type.property.list.@this Typed => _typed;

    private List<global::app.type.item.setting.@this> _setting = [];
    /// <summary>The settings the step's words name (<c>%!llm.setting.cache%</c> → llm's,
    /// <c>%!app.test.setting.parallel%</c> → test's), a fresh value each, in the order written — what the
    /// builder teaches the step's options from (its <c>Path</c> and its <c>Rows</c>). Left by the walk;
    /// empty until then. Build-time only.</summary>
    [JsonIgnore, LlmBuilder]
    public IReadOnlyList<global::app.type.item.setting.@this> Setting => _setting;

    private bool _hasKey;
    /// <summary>The step's words read one of the app's by its key (<c>%!app.goal["/show"]%</c>) — the builder then
    /// teaches that form. Left by the walk; false until then. Build-time only.</summary>
    [JsonIgnore, LlmBuilder]
    public bool HasKey => _hasKey;

    /// <summary>This step at the build's walk: its code — or, while it has none, the code its certain
    /// picks already know (<c>Pick.Known</c>) — walked action by action over <paramref name="scratch"/>,
    /// leaving <see cref="Typed"/>, <see cref="Setting"/> and <see cref="HasKey"/>. One error per property the
    /// store says is the wrong type.</summary>
    public async Task<List<global::app.error.@this>> Scope(global::app.actor.context.@this scratch)
    {
        var variables = new global::app.type.item.variable.parser.@this(Text, scratch.App.type.list).Variable;
        // each %!…% names the settings class its longest path goes by — a fresh value of it (its defaults), the one
        // the settings find for that path (the value holds its Path and its Rows)
        _setting = variables
            .Select(v => v.Paths.LastOrDefault() is { } path ? scratch.Setting.Find(path) : null)
            .Select(found => found is { Success: true } ? found.Peek() as global::app.type.item.setting.@this : null)
            .OfType<global::app.type.item.setting.@this>().DistinctBy(s => s.Path).ToList();
        _hasKey = variables.Any(v => v.IsKeyed);
        // the bare names the step's words write: %name% — not a setting (%!x%), not a way in (%x.y%)
        var names = variables
            .Where(v => v.IsBare).Select(v => v.Code.Root.Name).Distinct().ToList();
        var known = new Dictionary<string, global::app.type.@this>();
        var declined = new List<global::app.error.@this>();
        var actions = (Code.Count > 0 ? Code : Pick.Known).Items().ToList();
        // from its condition or its loop on, what the step does may not run
        body.@this? body = null;
        // before each action — and once for a step whose code nothing knows yet
        for (int i = 0; i < Math.Max(1, actions.Count); i++)
        {
            if (body == null && i < actions.Count && actions[i].IsGate) body = new(scratch);
            foreach (var name in names.Where(n => !known.ContainsKey(n)))
                if (await scratch.Variable.Get(name) is { IsInitialized: true, Type: { } type } && type.Name != "item")
                    known[name] = type;
            if (i < actions.Count) declined.AddRange(await actions[i].Scope(scratch));
        }
        if (body != null) await body.Leave();
        _typed = new();
        foreach (var name in names.Where(known.ContainsKey))
            _typed.Add(new global::app.type.property.@this { Name = name, Type = known[name] });
        return declined;
    }
}
