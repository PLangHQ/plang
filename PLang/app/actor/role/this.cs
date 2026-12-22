namespace app.actor.role;

/// <summary>
/// What an actor is in its app — the app's system, or a user: the name the actor goes by, and who it acts for. Each kind
/// answers for itself.
/// </summary>
internal abstract class @this
{
    /// <summary>The name an actor of this role goes by (<c>System</c>, <c>User</c>), shown in its prompts and its rows'
    /// addresses. Not the choice a step names an actor by (<see cref="actor.Name"/>, <c>actor=system</c>): that is what a
    /// program writes.</summary>
    internal abstract string Name { get; }

    /// <summary>The actor of this role in <paramref name="list"/>: another app's actor that stands where this one does.</summary>
    internal abstract global::app.actor.@this In(global::app.actor.list.@this list);

    /// <summary>Who an actor of this role acts for, asked now in <paramref name="context"/>.</summary>
    internal abstract System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context);
}
