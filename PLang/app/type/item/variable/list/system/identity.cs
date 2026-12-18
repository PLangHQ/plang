namespace app.type.item.variable.list.system;

/// <summary><c>%Identity%</c>: the identity the asker's actor acts for (none for a user).</summary>
internal sealed class identity : variable
{
    internal override string Called => global::app.type.item.variable.Reserved.Identity;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
    {
        // the actor's answer whole, its failure too, as the asker's own Data under this name
        var answer = (await context.Actor.Identity(context)).Copy(context);
        answer.Name = Called;
        return answer;
    }
}
