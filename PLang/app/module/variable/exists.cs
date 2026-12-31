namespace app.module.variable;

/// <summary>Whether what the variable holds is there: its value answers, unread. A variable that isn't set is a no.</summary>
[Action("exists"), global::app.Attributes.Question]
public partial class Exists : IContext
{
    public partial data.@this<app.type.item.variable.@this> Name { get; init; }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start()
    {
        var read = await (await Name.Value())!.Start(Context);
        // a read that fails is neither yes nor no
        if (!read.Success) return Context.Error<global::app.type.item.@bool.@this>(read.Error!);
        if (!read.IsInitialized) return Context.Ok<global::app.type.item.@bool.@this>(false);
        return await read.Peek().Exists(Context);
    }
}
