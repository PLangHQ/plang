namespace app.module.variable;

[Action("remove", Cacheable = false)]
public partial class Remove : IContext
{
    public partial data.@this<app.type.item.variable.@this> Name { get; init; }

    public async Task<data.@this> Start()
    {
        // what is bound before the remove refuses it or answers in its place: that is the action's answer
        var removed = await Context.Variable.Remove(await Name.Value());
        return removed is { Success: false } or { Handled: true } ? removed : Data();
    }
}
