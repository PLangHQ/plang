namespace app.module.list;

[Action("remove", Cacheable = false)]
public partial class Remove : IContext
{
    public partial data.@this<app.type.item.variable.@this> ListName { get; init; }
    public partial data.@this Value { get; init; }
    [Default(-1)]
    public partial data.@this<global::app.type.item.number.@this> At { get; init; }

    // the change is the list's alone (a new list, nothing else touched): Change makes it again on a newer list written
    // in between
    public async Task<data.@this<app.type.item.list.@this>> Start() => data.@this<app.type.item.list.@this>.From(
        await Value.Given(value => ListName.Use(name => name.Change<app.type.item.list.@this>(Context, list => At.Use(at => list.Remove(value, at, Context))))));
}
