namespace app.type.item.variable.list.system;

/// <summary><c>%Identity%</c>: who the app is asked by, as its origin answers the asker: in a request its caller, whichever
/// actor asks; else the identity the asker's actor acts for (none for a user).</summary>
internal sealed class identity : builtin
{
    internal override string Called => Reserved.Identity;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => await context.App.origin.Identity(context);
}
