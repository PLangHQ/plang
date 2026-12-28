namespace app.type.item.@bool.serializer;

using TokenKind = global::app.type.format.TokenKind;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.type.item.@bool.@this"/> — the type reads its own value off the
/// single decode pass: a <c>bool</c> token is the value, a text that says true or false
/// parses, a null or a text with nothing in it is a typed absence, and anything else
/// written as one is refused. Format-agnostic: it serves any <c>IReader</c>.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        // the app's bool type by reference, with the kind the reader is handed (none: the type itself)
        var type = reader.Context.App.type.list[typeof(global::app.type.item.@bool.@this)].Kinded(kind);
        if (reader.Null()) return new global::app.type.item.@null.@this(type);
        switch (reader.Peek())
        {
            case TokenKind.Bool: return new global::app.type.item.@bool.@this(reader.Bool(), type);
            case TokenKind.String:
                var text = reader.String();
                if (bool.TryParse(text, out var parsed)) return new global::app.type.item.@bool.@this(parsed, type);
                // a text with nothing in it says nothing
                if (string.IsNullOrWhiteSpace(text)) return new global::app.type.item.@null.@this(type);
                break;
        }
        // written as a bool it is none, and the read says so; a value already held, written on a bool member (--test.enabled=5),
        // leaves it empty, which is off
        return reader.Source is null ? new global::app.type.item.@null.@this(type)
            : throw new System.FormatException("a bool is true or false");
    }
}
