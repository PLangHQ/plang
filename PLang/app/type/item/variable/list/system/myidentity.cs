namespace app.type.item.variable.list.system;

/// <summary><c>%MyIdentity%</c>: the app's identity, its System actor's, as it answers the asker.</summary>
internal sealed class myidentity : builtin
{
    internal override string Called => Reserved.MyIdentity;

    internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => new(context.App.actor.list.System.Identity(context));
}
