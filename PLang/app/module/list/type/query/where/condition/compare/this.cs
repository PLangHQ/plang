using Data = global::app.data.@this;
using List = global::app.type.item.list.@this;

namespace app.module.list.type.query.where.condition.compare;

/// <summary>One field compared to a value — <c>{field: "age", op: "&gt;", value: 20}</c>. The rows keep the
/// elements whose field holds (<c>list.Where</c>); a field or a value written as a %variable% is the one read at
/// run.</summary>
public sealed class @this : condition.@this
{
    // the field as written — read as a text where the query runs, which a secret is not
    private readonly Data _field;
    private readonly global::app.data.Operator _op;
    private readonly Data _value;

    private @this(Data field, global::app.data.Operator op, Data value)
    {
        _field = field;
        _op = op;
        _value = value;
    }

    /// <summary>What <paramref name="comparison"/> holds: its field, its operator (<c>==</c> when none is
    /// written) and its value. One that doesn't read is why on <c>data</c>.</summary>
    internal static @this? Create(global::app.type.item.dict.@this comparison, Data data, global::app.actor.context.@this context)
    {
        if (comparison.Get("field", context) is not { } field || field.Peek()?.ToString() is not { Length: > 0 })
            return Refused<@this>(data, "a condition names its field: {field, op, value}");
        var op = comparison.Get("op", context)?.Peek()?.ToString() ?? "==";
        var known = global::app.data.Operator.Choices(context);
        if (!known.Contains(op, StringComparer.OrdinalIgnoreCase))
            return Refused<@this>(data, $"Unsupported operator: '{op}'. Valid: {string.Join(", ", known)}");
        return new(field, new global::app.data.Operator(op), comparison.Get("value", context) ?? context.Null("value"));
    }

    // the value and the field read where the query runs, in its step (a %variable% not set fails, VariableNotFound),
    // then compared
    internal override async System.Threading.Tasks.Task<Data> Keep(List rows, global::app.actor.context.@this context)
    {
        var value = await _value.Settle();
        if (!value.Success) return value;
        return await _field.As<global::app.type.item.text.@this>().Use(field => rows.Where(field, _op, value, context));
    }

    internal override async System.Threading.Tasks.ValueTask Output(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        writer.Name("field"); writer.String(_field.Peek().ToString() ?? "");
        writer.Name("op"); writer.String(_op.Value);
        writer.Name("value"); await _value.Output(writer);
        writer.EndObject();
    }
}
