namespace app.type.item.list.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.type.item.list.@this"/> — the list streams its own elements off the
/// single decode pass (store raw, type on read). Each slot is read raw via
/// <see cref="app.type.item.serializer.json.Entry"/>: a scalar streams with no
/// DOM, a nested container / <c>@schema:data</c> element narrows through the parser.
/// The element walk lives on the container, not in Wire.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this("list", kind), context]);
        var parser = context.Json;
        // An authored list (the reader's source carries "plang") is born a template and re-resolves its `%ref%` string
        // leaves on read — list.@this.Value → Resolve. A runtime-ingest read (no source template) stays literal.
        var type = context.App.type.list[typeof(global::app.type.item.list.@this)].Kinded(kind, reader.Source?.Type.Template);
        // the rows filled once, in place: the list takes them as they stand, no second copy
        var rows = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
        // The element type rides as this list's kind (list<action> = {list, kind:action}). A bare element
        // reads ITSELF through the element type's reader — its own (a .pr's action → its params), else as
        // a record its Create makes (a list of messages holds messages). An element the list wrote as its
        // Data row ({type, value} — how a list writes every element) is that Data, as every container's
        // typed entry is: its own type says what it is. A list of no kind streams each element as a raw
        // slot. Generic — the list is about type X, never a specific element.
        var elementReader = kind is { } elementType
            ? reader.View.Reader(context.App.type.list[new global::app.type.@this(elementType), context], null, context)
            : null;
        // a list given one value (a prompt written as text for a list of messages) holds that one element
        if (reader.Peek() != global::app.type.format.TokenKind.Array)
        {
            rows.Add(elementReader is null ? parser.Entry(ref reader) : elementReader.Read(ref reader, null));
            return new global::app.type.item.list.@this(rows.ToImmutable(), type);
        }
        // rows whose type says what is in one are of the very type the list was kept with
        var row = reader.Source?.Type is { Name: "list", Element: { IsShaped: true } its } && global::app.type.schema.@this.IsKept(reader.View) ? its : null;
        var make = row == null ? null : new global::app.type.schema.make.@this(context);
        reader.BeginArray();
        while (reader.NextElement())
        {
            if (make != null) rows.Add(make.Entry(row!, ref reader));
            else if (elementReader is null) rows.Add(parser.Entry(ref reader));
            // a typed entry is an object; any other token is a bare element
            else if (reader.Peek() != global::app.type.format.TokenKind.Object) rows.Add(elementReader.Read(ref reader, null));
            else rows.Add(Element(elementReader, parser, ref reader));
        }
        reader.EndArray();
        return new global::app.type.item.list.@this(rows.ToImmutable(), type);
    }

    // An object element: the Data row the list wrote, else a bare element its type reads over its bytes, in the read's
    // view, of its source.
    private object? Element<TReader>(global::app.type.reader.ITypeReader element,
        global::app.type.item.serializer.json parser, ref TReader reader)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var raw = reader.RawValue();
        if (parser.Typed(raw, reader.View, reader.Source) is { } row) return row;
        var utf8 = new System.Text.Json.Utf8JsonReader(raw);
        utf8.Read();
        var bare = new global::app.type.item.kind.json.Reader(utf8, raw, reader.View, reader.Context, reader.Source);
        return element.Read(ref bare, null);
    }
}
