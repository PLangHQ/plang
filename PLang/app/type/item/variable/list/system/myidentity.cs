namespace app.type.item.variable.list.system;

/// <summary><c>%MyIdentity%</c>: the app's identity, its System actor's, as it answers the asker.</summary>
internal sealed class myidentity : builtin
{
    internal override string Called => Reserved.MyIdentity;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => await context.App.actor.list.System.Identity(context);
}
