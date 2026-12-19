using Verb = global::app.type.item.path.verb;
using Identity = global::app.module.identity.Identity;

namespace app.module.access.type.access;

/// <summary>An access to the paths its pattern matches (<c>/data/**</c>): its glob, born once with it.</summary>
public sealed class glob : @this, global::app.snapshot.IView<glob>
{
    static global::app.View global::app.snapshot.IView<glob>.View => View;

    /// <summary>The store's table glob accesses are kept in, each under its verb and its pattern: a check walks them
    /// all.</summary>
    internal const string Rows = "access.glob";

    internal override string Table => Rows;

    private readonly global::app.type.item.path.Glob _glob;

    internal glob(Identity identity, global::app.type.item.path.@this path, global::app.type.item.path.Glob pattern,
        IReadOnlySet<Verb> verbs, bool session, global::app.type.@this type) : base(identity, path, verbs, session, type)
        => _glob = pattern;

    private protected override System.Threading.Tasks.ValueTask<bool> Covers(global::app.type.item.path.@this path,
        global::app.actor.context.@this context)
        => new(_glob.Matches(path));
}
