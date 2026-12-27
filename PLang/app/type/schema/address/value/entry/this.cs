namespace app.type.schema.address.value.entry;

/// <summary>The <paramref name="address"/> of the schema of something in the kept value that <paramref name="value"/> is of:
/// what its field <paramref name="name"/> holds, or the value itself with no name; and in that, a row of a row, as many times
/// as <paramref name="depth"/> says.</summary>
internal sealed class @this(schema.@this address, value.@this value, string? name, int depth)
    : schema.address.@this(address.Place!.Value, address.By, address.Name)
{
    // What the value it is in says it is; what the file says, for one that is of another type than is said there.
    private protected override async System.Threading.Tasks.ValueTask<global::app.type.@this> Find(global::app.actor.context.@this context)
    {
        var type = await value.Open(context);
        var its = name == null ? type : type.Field(name)?.Type ?? type.Schema?.Of(name);
        for (var at = 0; at < depth; at++) its = its?.Element;
        return its?.Schema?.IsSame(this) == true ? its : await base.Find(context);
    }
}
