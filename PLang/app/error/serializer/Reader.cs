namespace app.error.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for <see cref="app.error.@this"/> — the
/// read-back mirror of <see cref="app.error.@this.Write"/> (<c>{id, message, key, status, createdUtc,
/// fixSuggestion?, helpfulLinks?, list?}</c>), each causing error read back the same way.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    /// <summary>An error is structure, read where it is found — a received failure is known at once.</summary>
    public bool IsEager => true;

    /// <summary>An error is an object (or null); a string there names a variable holding one.</summary>
    public bool Reads(global::app.type.format.TokenKind token)
        => token is global::app.type.format.TokenKind.Object or global::app.type.format.TokenKind.Null;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this("error", kind), context]);
        reader.BeginObject();
        string id = "", message = "", key = "Error";
        global::app.type.item.status.@this status = 400;
        var createdUtc = System.DateTime.UtcNow;
        string? fixSuggestion = null, helpfulLinks = null;
        var causes = new System.Collections.Generic.List<global::app.error.@this>();
        while (reader.NextName(out var name))
        {
            switch (name.ToLowerInvariant())
            {
                case "id":            id = reader.String(); break;
                case "message":       message = reader.String(); break;
                case "key":           key = reader.String(); break;
                case "status":
                    if (reader.View.Reader(context.App.type.list["status"], null, context).Read(ref reader, null) is global::app.type.item.status.@this read)
                        status = read;
                    break;
                case "createdutc":    createdUtc = reader.DateTime(); break;
                case "fixsuggestion": fixSuggestion = reader.String(); break;
                case "helpfullinks":  helpfulLinks = reader.String(); break;
                case "list":
                    reader.BeginArray();
                    while (reader.NextElement())
                        if (Read(ref reader, kind) is global::app.error.@this cause) causes.Add(cause);
                    reader.EndArray();
                    break;
                default: reader.Skip(); break;
            }
        }
        reader.EndObject();
        return global::app.error.@this.Restore(id, message, key, status, createdUtc, fixSuggestion, helpfulLinks, causes);
    }
}
