namespace app.type.reader;

/// <summary>
/// The type-owned, format-agnostic value read — the read-side mirror of a value's own
/// <c>Write(IWriter)</c>. The type <em>pulls</em> its own value
/// off an <see cref="app.type.format.IReader"/> (<c>reader.Long()</c>,
/// <c>reader.BeginArray()</c>, …) and constructs itself, knowing only the abstract
/// reader — never the concrete format. The same impl serves every front-end: a
/// <c>json.Reader</c> over the <c>.pr</c> value token, a <c>csv.Reader</c> over a
/// content payload, a bytes reader over a binary blob.
///
/// <para>The read method is generic over the reader with the <c>allows ref struct</c>
/// anti-constraint so a stack-only <c>ref struct</c> reader (e.g.
/// <c>json.Reader</c> over <c>Utf8JsonReader</c>) crosses without boxing,
/// monomorphized per format at the call site. The reader is threaded <b>by ref</b>
/// so its single embedded cursor advances in place.</para>
/// </summary>
public interface ITypeReader
{
    /// <summary>
    /// The kind variant this reader handles within its type
    /// (<c>"json"</c>/<c>"csv"</c>/…), or <see cref="@this.AnyKind"/> (<c>"*"</c>)
    /// when the type reads uniformly across kinds. The parent folder names the
    /// PLang type; this names the kind — the (type, kind) registry key.
    /// </summary>
    string Kind { get; }

    /// <summary>
    /// The view this reader reads for (a goal's key under <see cref="global::app.View.Snapshot"/>), or null when it reads
    /// in every view. A view's reader answers in that view; every other read takes the type's own — the (type, kind,
    /// view) registry key.
    /// </summary>
    global::app.View? View => null;

    /// <summary>
    /// True when this type's values are STRUCTURE sitting in the stream rather than content to
    /// fetch later — read me off the stream where I am found, never slice me into a lazy wire.
    /// <para>Laziness is the default and deliberate (store raw, type on first touch), and it is
    /// right for content a value may never be asked for. It is wrong for a value a consumer reaches
    /// through directly, because a slice does not answer <c>Peek</c> — it answers only the async
    /// ask, and a caller navigating structure has no reason to expect that. The type declares this
    /// about itself; nothing downstream keeps a list of which types are eager.</para>
    /// </summary>
    bool IsEager => false;

    /// <summary>
    /// Whether this type's value can stand in the stream as <paramref name="token"/> — a structure is an object (or
    /// null), never a string: a string where a snapshot stands names a variable holding one, for the run to fill.
    /// By default a reader reads whatever it is handed (a variable's name is its string).
    /// </summary>
    bool Reads(app.type.format.TokenKind token) => true;

    /// <summary>
    /// Pull this type's value off <paramref name="reader"/>, positioned at the
    /// value's first token, and return the born-native instance. The cursor is
    /// left on the value's last token (the <see cref="app.type.format.IReader"/>
    /// contract). <paramref name="kind"/> is the concrete kind being read (the
    /// registry may have matched via the wildcard). What the read is about — its view, its asker, the source it reads —
    /// is the reader's own.
    /// </summary>
    global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : app.type.format.IReader, allows ref struct;
}
