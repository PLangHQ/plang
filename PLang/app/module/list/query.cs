using Query = global::app.module.list.type.query.@this;

namespace app.module.list;

/// <summary>
/// What a query takes from a list — <c>filter %users% where type is "student" and age &gt; 20, group by name,
/// distinct, order by age</c> — in one step. The parts run in SQL's order unless the action's setting
/// (<c>%!list.query.setting.execution%</c>) says <c>written</c>. The list is unchanged: the answer is a new list.
/// </summary>
[Action("query", Cacheable = false)]
public partial class query : IContext
{
    [IsNotNull, global::app.Attributes.Input]
    public partial data.@this<app.type.item.list.@this> List { get; init; }

    [IsNotNull]
    public partial data.@this<Query> Query { get; init; }

    [Default(global::app.module.list.type.query.execution.sql)]
    public partial data.@this<global::app.type.item.choice.@this<global::app.module.list.type.query.execution>> Execution { get; init; }

    public async Task<data.@this<app.type.item.list.@this>> Start()
    {
        return data.@this<app.type.item.list.@this>.From(await List.Use(async list =>
        {
            // the step's own row is read as the plain dict it is, so its parts are read before a query is made of it; one
            // variable for the whole query is what it names
            data.@this written = Query;
            if (Query.IsVariable) written = await Query.Follow(Context);
            else if (Query.Peek() is app.type.item.source row)
                written = new data.@this("query", row.Declared(Context.App.type.list["dict"].Kinded(null, row.Type.Template)), context: Context);
            var opened = await Open(written);
            if (!opened.Success) return opened;
            return await opened.As<Query>().Use(query => Execution.Use(order => query.Run(list, order, Context)));
        }));
    }

    // What the query holds, each part of it read through its own door: a query is made by asking its parts what they are,
    // and one that is a %variable%, or came in a message and nobody has read, can't say. The Data itself is left as it is.
    private async Task<data.@this> Open(data.@this written)
    {
        var part = written.Copy(Context);
        var value = await part.Value();
        if (!part.Success) return part;
        if (value is app.type.item.dict.@this dict)
        {
            foreach (var entry in dict.Entries(Context).ToList())
            {
                var opened = await Open(entry);
                if (!opened.Success) return opened;
                dict = dict.Set(opened);
            }
            value = dict;
        }
        else if (value is app.type.item.list.@this list)
        {
            var rows = new List<data.@this>();
            foreach (var row in list.Items(Context))
            {
                var opened = await Open(row);
                if (!opened.Success) return opened;
                rows.Add(opened);
            }
            value = new app.type.item.list.@this(rows, Context.App.type.list["list"]);
        }
        return new data.@this(part.Name, value, context: Context);
    }
}
