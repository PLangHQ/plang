using Data = global::app.data.@this;
using List = global::app.type.item.list.@this;

namespace app.module.list.type.query.where.condition.@or;

/// <summary>Conditions of which one must hold: each keeps from the rows, and the rows' elements any of them kept
/// are the answer, in the rows' order.</summary>
public sealed class @this : condition.@this
{
    private readonly IReadOnlyList<condition.@this> _condition;

    private @this(IReadOnlyList<condition.@this> condition) => _condition = condition;

    /// <summary>The <paramref name="conditions"/>, one to hold; null with why on <c>data</c>.</summary>
    internal static @this? Create(Data conditions, Data data, global::app.actor.context.@this context)
        => Read(conditions, "or", data, context) is { } either ? new(either) : null;

    internal override async System.Threading.Tasks.Task<Data> Keep(List rows, global::app.actor.context.@this context)
    {
        // the rows' elements held once, as Data: a condition keeps these very elements, an `or` in this one too, so one
        // kept is known by reference
        var plain = context.App.type.list["list"];
        var elements = rows.Items(context).ToList();
        var list = new List(elements, plain);
        var matches = new HashSet<Data>(ReferenceEqualityComparer.Instance);
        foreach (var condition in _condition)
        {
            var answered = await condition.Keep(list, context);
            if (!answered.Success) return answered;
            var one = await answered.Use<List>(left =>
            {
                foreach (var element in left.Items(context)) matches.Add(element);
                return System.Threading.Tasks.Task.FromResult(answered);
            });
            if (!one.Success) return one;
        }
        // a value answers a change with a new list of its kind (a table with its columns), its elements shared; a program's
        // structure answers itself, changed, so it is asked through another object over its rows, and gives a plain list
        var same = (List)rows.Retype(rows.Type);
        var kept = same.Add(new List(plain));
        if (ReferenceEquals(kept, same))
            return await plain.Create(elements.Where(matches.Contains).ToList(), context);
        for (int at = elements.Count - 1; at >= 0; at--)
            if (!matches.Contains(elements[at])) kept = kept.RemoveAt(at);
        return await kept.Type.Create(kept, context);
    }

    internal override async System.Threading.Tasks.ValueTask Output(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        writer.Name("or");
        writer.BeginArray(_condition.Count);
        foreach (var condition in _condition) await condition.Output(writer);
        writer.EndArray();
        writer.EndObject();
    }
}
