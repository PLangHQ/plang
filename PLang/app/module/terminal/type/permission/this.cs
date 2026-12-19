using Verb = global::app.type.item.path.verb;

namespace app.module.terminal.type.permission;

/// <summary>
/// What a program the terminal starts may touch: a path and the verbs it may use there
/// (<c>terminal.start(…, Permission=[{path, verbs}])</c>). The kernel holds the program to it; the app gives none of it
/// that the app may not touch itself (each verb passes the path's gate first).
/// </summary>
[global::app.Attributes.PlangType("permission")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "object";

    /// <summary>What a permission is offered in a step: that the step gives one — the writer fills its
    /// <c>{path, verbs}</c> from the step's words.</summary>
    public static IReadOnlyList<global::app.type.item.@this> Offer => [global::app.type.item.given.@this.Instance];

    /// <summary>Where; null when it names none.</summary>
    [Out, Store] public global::app.type.item.path.@this? Path { get; }

    /// <summary>What the program may do there.</summary>
    [Out, Store] public IReadOnlySet<Verb> Verbs { get; }

    /// <summary>A permission born holding <paramref name="type"/>, the terminal's permission.</summary>
    public @this(global::app.type.item.path.@this? path, IReadOnlySet<Verb> verbs, global::app.type.@this type) : base(type)
    {
        Path = path;
        Verbs = verbs;
    }

    /// <summary>A permission writes its own form in every view: <c>{path, verbs}</c>.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w)
    {
        w.BeginObject();
        w.Name("path");
        if (Path is null) w.Null(); else await Path.Output(w);
        w.Name("verbs");
        w.BeginArray(Verbs.Count);
        foreach (var verb in Verbs) w.String(verb.ToString());
        w.EndArray();
        w.EndObject();
    }

    /// <summary>A permission as <paramref name="value"/> holds it: itself, or <c>{path, verbs}</c>; anything else is
    /// declined.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        var context = data.Context!;
        if (value is not global::app.type.item.dict.@this dict)
        {
            data.Fail(new global::app.error.@this(
                $"%{data.Name}% holds a {((value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name)} — 'permission' is {{path, verbs}}.",
                "CreateItemDeclined", 400));
            return null;
        }

        global::app.type.item.path.@this? path = null;
        switch (dict.Get("path", context)?.Peek())
        {
            case global::app.type.item.path.@this held: path = held; break;
            case { } named when named.ToString() is { Length: > 0 } location && !string.IsNullOrWhiteSpace(location):
                var carrier = new global::app.data.@this("path", location, context: context);
                path = global::app.type.item.path.@this.Create(location, null, carrier);
                if (path is null) { data.Fail(carrier.Error ?? new global::app.error.@this($"{location} is no path", "PermissionInvalid", 400)); return null; }
                break;
        }

        var verbs = new HashSet<Verb>();
        if (dict.Get("verbs", context)?.Peek() is global::app.type.item.list.@this list)
            foreach (var entry in list.Items(context))
                if (System.Enum.TryParse<Verb>(entry.Peek()?.ToString(), ignoreCase: true, out var verb)) verbs.Add(verb);

        return new @this(path, verbs, context.App.type.list[typeof(@this)]);
    }
}
