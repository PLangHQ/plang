namespace app.type.item.@bool.serializer;

using TokenKind = global::app.type.format.TokenKind;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.type.item.@bool.@this"/> — the type reads its own value off the
/// single decode pass. Mirror of <see cref="Default.Read"/> (the object-raw
/// reader it supersedes for the wire structural read): a <c>bool</c> token
/// becomes the wrapper directly; a string form parses; a null token is a typed
/// absence. Format-agnostic — the same impl serves any <c>IReader</c> front-end.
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
                // a text with nothing in it says nothing; any other is no bool, and the read says so
                if (string.IsNullOrWhiteSpace(text)) return new global::app.type.item.@null.@this(type);
                break;
        }
        throw new System.FormatException("a bool is true or false");
    }
}
