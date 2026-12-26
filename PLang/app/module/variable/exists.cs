namespace app.module.variable;

[Action("exists"), global::app.Attributes.Question]
public partial class Exists : IContext
{
    public partial data.@this<app.type.item.variable.@this> Name { get; init; }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start()
    {
        var read = await (await Name.Value())!.Start(Context);
        // a read that fails is neither yes nor no
        return read.Success ? Context.Ok<global::app.type.item.@bool.@this>(read.IsInitialized)
            : Context.Error<global::app.type.item.@bool.@this>(read.Error!);
    }
}
