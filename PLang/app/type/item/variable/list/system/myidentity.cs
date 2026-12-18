namespace app.type.item.variable.list.system;

/// <summary><c>%MyIdentity%</c>: the app's identity, its System actor's, as the asker reads it.</summary>
internal sealed class myidentity : variable
{
    internal override string Called => global::app.type.item.variable.Reserved.MyIdentity;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
    {
        // the System's answer whole, its failure too, as the asker's own Data under this name
        var answer = (await context.App.actor.list.System.Identity(context)).Copy(context);
        answer.Name = Called;
        return answer;
    }
}
