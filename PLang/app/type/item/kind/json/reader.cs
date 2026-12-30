using System.Text.Json;
using app.type.format;

namespace app.type.item.kind.json;

/// <summary>
/// JSON implementation of <see cref="IReader"/> — a <c>ref struct</c> holding a
/// <c>Utf8JsonReader</c> by value (a ref struct may contain a ref struct field;
/// a <em>ref field</em> to a ref struct is illegal, CS9050). Because the reader is
/// embedded by value, advances persist only while the <see cref="json.Reader"/>
/// itself is threaded <b>by ref</b> down the read chain
/// (<c>ITypeReader.Read&lt;TReader&gt;(ref TReader, …)</c>) — the single embedded
/// cursor is shared through the ref. At the STJ bridge a converter copies its
/// <c>Utf8JsonReader</c> in (the ctor) and copies the advanced state back out
/// (<see cref="Inner"/>) so STJ's own position stays in sync.
///
/// <para>Stack-only and never boxed: a type pulls from it through the generic
/// read seam, monomorphized to this concrete reader at the call site.</para>
/// </summary>
public ref struct Reader : IReader
{
    private Utf8JsonReader _r;
    // The bytes the reader is reading over, when this reader OWNS them (the entry path).
    // With it, RawValue() slices a structured value's sub-tree straight off the buffer — no
    // DOM. Null when STJ drives the read (nested Data): RawValue() falls back to DOM there.
    private readonly byte[]? _buffer;

    /// <summary>A reader over <paramref name="r"/>, made for this read: the view its bytes were written for, its asker,
    /// and what it reads (null: nothing known).</summary>
    public Reader(Utf8JsonReader r, global::app.View view, global::app.actor.context.@this context,
        global::app.type.item.source? source = null)
        : this(r, null, view, context, source) { }

    /// <summary>A reader over <paramref name="buffer"/>, whose bytes it owns, so a structured value's sub-tree is sliced
    /// straight off them.</summary>
    public Reader(Utf8JsonReader r, byte[]? buffer, global::app.View view, global::app.actor.context.@this context,
        global::app.type.item.source? source = null)
    {
        _r = r;
        _buffer = buffer;
        View = view;
        Context = context;
        Source = source;
    }

    /// <inheritdoc/>
    public global::app.View View { get; }

    /// <inheritdoc/>
    public global::app.actor.context.@this Context { get; }

    /// <inheritdoc/>
    public global::app.type.item.source? Source { get; }

    /// <summary>The arrival of the signature over the whole content, taken by the one read here on top; none for content
    /// from inside something else. It says nothing of whose the bytes are: that is <see cref="Source"/>'s.</summary>
    internal global::app.type.item.signature.@this.Arrival? Arrival { get; init; }

    /// <summary>
    /// The embedded reader, by ref — to copy the advanced position back into the
    /// STJ converter's own <c>Utf8JsonReader</c> after driving a value read, and
    /// to delegate a sub-entity that still owns an STJ <c>JsonConverter</c> (the
    /// <c>type</c> descriptor, <c>path</c>) without desyncing the single pass.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.UnscopedRef]
    internal ref Utf8JsonReader Inner => ref _r;


    public TokenKind Peek() => _r.TokenType switch
    {
        JsonTokenType.Number => TokenKind.Number,
        JsonTokenType.String => TokenKind.String,
        JsonTokenType.True or JsonTokenType.False => TokenKind.Bool,
        JsonTokenType.Null => TokenKind.Null,
        JsonTokenType.StartArray => TokenKind.Array,
        JsonTokenType.StartObject => TokenKind.Object,
        _ => throw new JsonException($"json.Reader.Peek: not positioned at a value token ({_r.TokenType})"),
    };

    // Each read takes the token it is at only as what it says it is; any other token, or text that isn't one, is
    // refused as this reader refuses a wrong shape (a JsonException), never the token reader's own throw.
    public bool Null() => _r.TokenType == JsonTokenType.Null;
    public bool Bool() => _r.TokenType is JsonTokenType.True or JsonTokenType.False ? _r.GetBoolean() : throw Refusal("a bool");
    public int Int() => _r.TokenType == JsonTokenType.Number && _r.TryGetInt32(out var value) ? value : throw Refusal("an int");
    public long Long() => _r.TokenType == JsonTokenType.Number && _r.TryGetInt64(out var value) ? value : throw Refusal("a long");
    // The token's raw text, read by number's one rule (an integer long or past it exact, else double).
    public object Number() => _r.TokenType == JsonTokenType.Number
        && global::app.type.item.number.@this.Parse(System.Text.Encoding.UTF8.GetString(_r.ValueSpan)) is { } value
        ? value : throw Refusal("a number");
    public float Float() => _r.TokenType == JsonTokenType.Number && _r.TryGetSingle(out var value) ? value : throw Refusal("a float");
    public double Double() => _r.TokenType == JsonTokenType.Number && _r.TryGetDouble(out var value) ? value : throw Refusal("a double");
    public decimal Decimal() => _r.TokenType == JsonTokenType.Number && _r.TryGetDecimal(out var value) ? value : throw Refusal("a decimal");
    public string String() => _r.TokenType is JsonTokenType.String or JsonTokenType.PropertyName ? _r.GetString() ?? "" : throw Refusal("a string");
    public byte[] Bytes() => _r.TokenType == JsonTokenType.String && _r.TryGetBytesFromBase64(out var value) ? value : throw Refusal("base64 bytes");
    public System.DateTime DateTime() => _r.TokenType == JsonTokenType.String && _r.TryGetDateTime(out var value) ? value : throw Refusal("a date");
    public System.DateTimeOffset DateTimeOffset() => _r.TokenType == JsonTokenType.String && _r.TryGetDateTimeOffset(out var value) ? value : throw Refusal("a date");
    // The writer emits TimeSpan via ToString("c"); read it back the same way.
    public System.TimeSpan TimeSpan() => System.TimeSpan.TryParseExact(String(), "c", System.Globalization.CultureInfo.InvariantCulture, out var value)
        ? value : throw Refusal("a span");
    public System.Guid Guid() => _r.TokenType == JsonTokenType.String && _r.TryGetGuid(out var value) ? value : throw Refusal("a guid");

    // A token that isn't what the read asked for, said as this reader says a wrong shape.
    private JsonException Refusal(string expected) => new($"json.Reader: expected {expected}, got {_r.TokenType}");

    public void BeginArray()
    {
        if (_r.TokenType != JsonTokenType.StartArray)
            throw new JsonException($"json.Reader.BeginArray: expected StartArray, got {_r.TokenType}");
    }

    public bool NextElement()
    {
        _r.Read();
        return _r.TokenType != JsonTokenType.EndArray;
    }

    public void EndArray()
    {
        if (_r.TokenType != JsonTokenType.EndArray)
            throw new JsonException($"json.Reader.EndArray: expected EndArray, got {_r.TokenType}");
    }

    public void BeginObject()
    {
        if (_r.TokenType != JsonTokenType.StartObject)
            throw new JsonException($"json.Reader.BeginObject: expected StartObject, got {_r.TokenType}");
    }

    public bool NextName(out string name)
    {
        _r.Read();
        if (_r.TokenType == JsonTokenType.EndObject) { name = ""; return false; }
        if (_r.TokenType != JsonTokenType.PropertyName)
            throw new JsonException($"json.Reader.NextName: expected PropertyName, got {_r.TokenType}");
        name = _r.GetString()!;
        _r.Read();   // position on the member value's first token
        return true;
    }

    public void EndObject()
    {
        if (_r.TokenType != JsonTokenType.EndObject)
            throw new JsonException($"json.Reader.EndObject: expected EndObject, got {_r.TokenType}");
    }

    public void Skip() => _r.Skip();

    /// <summary>
    /// The current value's raw bytes, off the reader — no DOM. A string is its UTF-8
    /// content (unescaped); a number/bool/null is the literal off the token; a structured
    /// value (object/array) is sliced from the owned buffer (token start → past Skip). Only
    /// the buffer-less STJ-nested case falls back to a single JsonDocument round-trip.
    /// </summary>
    public byte[] RawValue()
    {
        switch (_r.TokenType)
        {
            case JsonTokenType.String:
                return System.Text.Encoding.UTF8.GetBytes(_r.GetString() ?? "");
            case JsonTokenType.Null:
                return "null"u8.ToArray();
            case JsonTokenType.Number:
            case JsonTokenType.True:
            case JsonTokenType.False:
                return _r.HasValueSequence
                    ? System.Buffers.BuffersExtensions.ToArray(_r.ValueSequence)
                    : _r.ValueSpan.ToArray();
            default:   // StartObject / StartArray — a structured sub-tree
                if (_buffer != null)
                {
                    int start = (int)_r.TokenStartIndex;
                    _r.Skip();
                    return _buffer.AsSpan(start, (int)_r.BytesConsumed - start).ToArray();
                }
                using (JsonDocument doc = JsonDocument.ParseValue(ref _r))
                    return System.Text.Encoding.UTF8.GetBytes(doc.RootElement.GetRawText());
        }
    }

    /// <summary>
    /// The current value's VERBATIM document bytes — the raw token span exactly as it
    /// appears, quotes and escapes intact (<c>"line1\nline2"</c> comes back quoted, not
    /// decoded). Unlike <see cref="RawValue"/> (which decodes a string token to its
    /// content), this is byte-identical to the source when the buffer is owned (the entry
    /// path), so a <c>wire</c> slice written back verbatim keeps the document's — and its
    /// signature's — bytes. Structured tokens skip to their matching close; scalars are
    /// already fully read.
    /// <para>BUFFER-LESS (the STJ-nested read — a nested Data's value slot): there are no
    /// original bytes to slice (the DOM already normalized escapes/whitespace), so verbatim
    /// is genuinely unattainable. Falls back to a JsonDocument round-trip — functionally
    /// correct, still valid json (a string comes back quoted). BYTE-IDENTITY BOUNDARY: a
    /// NESTED signed-relay slot won't re-verify through this path; top-level signed relay IS
    /// byte-identical via the buffered entry. (This is the same limit <see cref="RawValue"/>
    /// carries for its structured fallback.)</para>
    /// </summary>
    public byte[] Slice()
    {
        if (_buffer == null)
            using (JsonDocument doc = JsonDocument.ParseValue(ref _r))
                return System.Text.Encoding.UTF8.GetBytes(doc.RootElement.GetRawText());
        int start = (int)_r.TokenStartIndex;
        if (_r.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
            _r.Skip();   // advance past the matching close; scalars are already fully read
        return _buffer.AsSpan(start, (int)_r.BytesConsumed - start).ToArray();
    }
}
