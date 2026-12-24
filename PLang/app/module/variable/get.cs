namespace app.module.variable;

/// <summary>
/// Retrieves a variable from the current context's variable store.
/// </summary>
[Action("get")]
public partial class Get : IContext
{
    public partial data.@this<app.type.item.variable.@this> Name { get; init; }

    public async Task<data.@this> Start()
    {
        var variable = (await Name.Value())!;
        if (await variable.Missing(Context) is { } missing) return Context.Error(missing.Error);
        return await variable.Start(Context);
    }
}
