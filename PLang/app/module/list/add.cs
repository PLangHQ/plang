namespace app.module.list;

[Action("add", Cacheable = false)]
public partial class Add : IContext
{
    public partial data.@this<app.type.item.variable.@this> ListName { get; init; }
    public partial data.@this Value { get; init; }
    [Default(-1)]
    public partial data.@this<global::app.type.item.number.@this> At { get; init; }

    // A list is born when the variable holds none (runs adding at once all reach one list); a refused birth or
    // write is the answer. Then the value is added — what the step gave, as it is now: a %variable% the value
    // names is followed here, and a template ({"text": "got %x%"}) renders here — it settles, as at a set — not
    // later against whatever its variables hold then.
    public async Task<data.@this<app.type.item.list.@this>> Start() => data.@this<app.type.item.list.@this>.From(
        await Value.Given(given => ListName.Use(async name =>
        {
            var value = await given.Settle();
            if (!value.Success) return value;
            var answer = await name.Ensure(() => Context.App.type.list["list"].Create(System.Array.Empty<object?>(), Context), Context);
            if (!answer.Success || answer.Handled) return answer;
            // the change is the list's alone (a new list, nothing else touched): Change makes it again on a newer list
            // written in between
            return await name.Change<app.type.item.list.@this>(Context, list => At.Use(at => list.Add(value, at, Context)));
        })));
}
