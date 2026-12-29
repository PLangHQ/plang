namespace app.module.variable;

/// <summary>Whether the variable is set, whatever it holds: a path to a file not written yet is. <see cref="Exists"/> asks
/// what it holds.</summary>
[Action("defined"), global::app.Attributes.Question]
public partial class Defined : IContext
{
    public partial data.@this<app.type.item.variable.@this> Name { get; init; }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start()
    {
        var read = await (await Name.Value())!.Start(Context);
        // a read that fails is neither yes nor no
        if (!read.Success) return Context.Error<global::app.type.item.@bool.@this>(read.Error!);
        return Context.Ok<global::app.type.item.@bool.@this>(read.IsInitialized);
    }
}
