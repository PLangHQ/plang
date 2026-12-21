namespace app.type.item.text.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.type.item.text.@this"/> — the type reads its own value off the single
/// decode pass. Borns the text directly from the string token, the same shape as
/// <see cref="Default.Read"/>, born with the reader's template mode
/// (the reader's source's template): an authored goal read carries <c>"plang"</c> and a
/// <c>%ref%</c> leaf borns a live template; a runtime-ingest read carries null and
/// the same bytes print literally. Text owns the holes-decision, taking the row's variables
/// (the reader's source's variable); resolution stays lazy at the door.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        // the app's text type by reference, with the kind and the template the read is handed
        var texts = reader.Context.App.type.list[typeof(global::app.type.item.text.@this)];
        if (reader.Null()) return new global::app.type.item.@null.@this(texts.Kinded(kind));
        return new global::app.type.item.text.@this(reader.String(), texts.Kinded(kind, reader.Source?.Type.Template), reader.Source?.Variable);
    }
}
