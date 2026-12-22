namespace app.type.item.variable.list.system;

/// <summary><c>%Identity%</c>: the identity the asker's actor acts for (none for a user), as it answers the asker.</summary>
internal sealed class identity : builtin
{
    internal override string Called => Reserved.Identity;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => await context.Actor.Identity(context);
}
