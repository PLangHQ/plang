namespace app.type.item.date.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.type.item.date.@this"/> — the type reads its own value off the
/// single decode pass. The writer emits an ISO <c>yyyy-MM-dd</c> String token
/// (<c>date.Write</c> → <c>w.String(ToString())</c>), so the reader pulls the
/// string and borns the <see cref="System.DateOnly"/>. A malformed string throws
/// <see cref="System.FormatException"/>, which <c>source.Value</c> turns into the
/// binding-named <c>MaterializeFailed</c>.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
        => reader.Null()
            ? new global::app.type.item.@null.@this(reader.Context.App.type.list[new global::app.type.@this("date", kind), reader.Context])
            : new global::app.type.item.date.@this(System.DateOnly.Parse(
                reader.String(), System.Globalization.CultureInfo.InvariantCulture),
                reader.Context.App.type.list[typeof(global::app.type.item.date.@this)]);
}
