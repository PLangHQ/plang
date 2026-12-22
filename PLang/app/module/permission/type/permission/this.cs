using Verb = global::app.type.item.path.verb;
using Identity = global::app.module.identity.Identity;

namespace app.module.permission.type.permission;

/// <summary>
/// A permission: to whom (an app's identity, its public key only) and what (the verbs). It is carried as the
/// <c>permission</c> property of a path's Data (<c>%x!permission%</c>), where the path says where; the signature on that
/// Data says who gave it and until when.
/// </summary>
[global::app.Attributes.PlangType("permission")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "object";

    /// <summary>The app it is for, by its public key: only that app can use it.</summary>
    [Out, Store] public Identity Identity { get; }

    /// <summary>What it allows.</summary>
    [Out, Store] public IReadOnlySet<Verb> Verbs { get; }

    /// <summary>Whether it is good for the asking app's run alone: held in its memory while it runs, never stored. Signed
    /// with the rest, so only its giver says it; one that reaches a store by any route counts for nothing there.</summary>
    [Out, Store] public bool Run { get; }

    /// <summary>A permission for <paramref name="identity"/>, kept by its public key alone (one handed whole, the app's own
    /// with its private key, keeps none of it), for the run alone when <paramref name="run"/>, born holding
    /// <paramref name="type"/>.</summary>
    internal @this(Identity identity, IReadOnlySet<Verb> verbs, bool run, global::app.type.@this type) : base(type)
    {
        Identity = Identity.Create(identity.PublicKey, identity.Type)!;
        Verbs = verbs;
        Run = run;
    }

    /// <summary>Whether it lets <paramref name="identity"/> <paramref name="verb"/>, by its own facts. Where is its path's,
    /// who gave it and until when its signature's.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Allows(Identity identity, Verb verb, global::app.actor.context.@this context)
        => Verbs.Contains(verb) && await Identity.Compare(identity, context) == global::app.data.Comparison.Equal;

    /// <summary>A permission writes its own form in every view: <c>{identity, verbs}</c>, its identity by its public
    /// key, each verb its word, and <c>run</c> when it is for the run alone (a permission for good writes none, so its
    /// form is the one it always had).</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w)
    {
        w.BeginObject();
        w.Name("identity"); w.String(Identity.PublicKey);
        w.Name("verbs");
        w.BeginArray(Verbs.Count);
        foreach (var verb in Verbs) w.String(verb.ToString());
        w.EndArray();
        if (Run) { w.Name("run"); w.Bool(true); }
        w.EndObject();
        return default;
    }

    /// <summary>A permission as <paramref name="value"/> holds it: itself, or its written form (<c>{identity, verbs}</c>);
    /// anything else is declined.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        var context = data.Context!;
        if (value is not global::app.type.item.dict.@this dict)
        {
            data.Fail(new global::app.error.@this(
                $"%{data.Name}% holds a {((value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name)}: a permission is made by 'give permission', or read from its own form.",
                "CreateItemDeclined", 400));
            return null;
        }
        // each field as its own type: the identity from its public key, each verb a choice of path.verb (one it doesn't
        // name refuses the permission, never narrows it); a field missing refuses it
        if (Identity.Create(dict.Get("identity", context)?.Peek(), context.App.type.list[typeof(Identity)]) is not { } identity)
            return Refused("its identity", data);
        if (dict.Get("verbs", context)?.Peek() is not global::app.type.item.list.@this list) return Refused("its verbs", data);
        var verbs = new HashSet<Verb>();
        var choice = context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)];
        foreach (var entry in list.Items(context))
        {
            if (global::app.type.item.choice.@this<Verb>.Create(entry.Peek(), choice, data) is not { } verb) return null;
            verbs.Add(verb.Value);
        }
        // for the run alone only when its form says so, a bool true; none is for good
        var run = dict.Get("run", context)?.Peek() is global::app.type.item.@bool.@this { Value: true };
        return new @this(identity, verbs, run, type ?? context.App.type.list[typeof(@this)]);
    }

    // A permission read from a form missing one of its fields: none, with why.
    private static @this? Refused(string field, global::app.data.@this data)
    {
        data.Fail(new global::app.error.@this($"%{data.Name}% is no permission: {field} is missing", "PermissionInvalid", 400));
        return null;
    }
}
