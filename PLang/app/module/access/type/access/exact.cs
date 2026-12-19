using Verb = global::app.type.item.path.verb;
using Identity = global::app.module.identity.Identity;

namespace app.module.access.type.access;

/// <summary>An access to one path: it covers that path alone, by the path's own equality (the place it names).</summary>
public sealed class exact : @this, global::app.snapshot.IView<exact>
{
    static global::app.View global::app.snapshot.IView<exact>.View => View;

    /// <summary>The store's table exact accesses are kept in, each under its verb and the place it names: a check finds
    /// the one for its question by that key.</summary>
    internal const string Rows = "access.exact";

    internal override string Table => Rows;

    internal exact(Identity identity, global::app.type.item.path.@this path, IReadOnlySet<Verb> verbs, bool session,
        global::app.type.@this type) : base(identity, path, verbs, session, type) { }

    private protected override System.Threading.Tasks.ValueTask<bool> Covers(global::app.type.item.path.@this path,
        global::app.actor.context.@this context)
        => new(Path.Equals(path));
}
