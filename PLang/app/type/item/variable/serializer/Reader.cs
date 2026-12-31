namespace app.type.item.variable.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for <c>variable</c> — a
/// name-slot (a write target, <c>type:variable</c>). The raw IS the variable name; the
/// reader pulls it and resolves the named variable (<see cref="app.type.item.variable.@this.Resolve"/>).
/// A variable names a thing, it is not a value parsed from bytes — so it resolves the name,
/// it does not coerce content.
/// <para>A name is the program's own to say: one in bytes that aren't the build's would name a variable of whoever reads
/// it, so it is never read. Where it stands it stays unread, and the rest of what holds it reads; the step that uses it
/// gets the refusal.</para>
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    /// <summary>A name is read where it stands: the program's own is the variable at once, any other is left there as an
    /// unread text.</summary>
    public bool IsEager => true;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Source is not { IsBuilt: false } source)
            return global::app.type.item.variable.@this.Resolve(reader.String(), reader.Context, reader.Source?.Variable);

        // an unread slice is the source only when it is opened, which is a use
        if (source is global::app.type.item.wire.@this)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "A variable that arrived is never read: it would name one of the program's own, and only the program itself names those.",
                "CreateItemDeclined", 400));
        var types = reader.Context.App.type.list;
        return new global::app.type.item.wire.text(System.Text.Json.JsonSerializer.Serialize(reader.String()),
            types[typeof(global::app.type.item.variable.@this)], types.Plang, reader.View);
    }
}
