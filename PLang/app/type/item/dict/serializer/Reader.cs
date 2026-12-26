namespace app.type.item.dict.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.type.item.dict.@this"/> — the dict streams its own entries off the
/// single decode pass (store raw, type on read). Each entry value is read raw via
/// <see cref="app.type.item.serializer.json.Entry"/>: a scalar streams with no
/// DOM, a nested container / <c>@schema:data</c> value narrows through the parser.
/// The entry walk lives on the container, not in Wire.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this("dict", kind), context]);
        reader.BeginObject();
        var parser = context.Json;
        // An authored dict (the reader's source carries "plang") is born a template and re-resolves its `%ref%` string
        // leaves on read — dict.@this.Value → Resolve. A runtime-ingest read (no source template) stays literal.
        var dict = new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)].Kinded(null, reader.Source?.Type.Template));
        // entries whose type says what is in one are of the very type the dict was kept with
        var row = reader.Source?.Type is { Name: "dict", Element: { IsShaped: true } its } && global::app.type.schema.@this.IsKept(reader.View) ? its : null;
        var make = row == null ? null : new global::app.type.schema.make.@this(context);
        while (reader.NextName(out var name))
            dict = dict.Set(name, make != null ? make.Entry(row!, ref reader) : parser.Entry(ref reader));
        reader.EndObject();
        return dict;
    }
}
