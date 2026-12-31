using System.Text.Json;

namespace app.data;

using type = global::app.type.@this;

/// <summary>
/// Wire reader for <c>app.data.@this</c> — the single point where the canonical
/// five-field shape <c>{name, type, value, properties, signature}</c> is parsed.
/// The <c>value</c> slot is read by the value's own reader (via the schema registry);
/// no per-type converter is needed. Read-only: a Data WRITES itself via
/// <c>Data.Output</c> (signing lives there), so this type only reads — through the
/// buffer-owning <see cref="ReadBuffered"/> entry.
/// </summary>
public class Wire
{
    /// <summary>
    /// The view this reader reads in. Owned per-instance — the plang serializer keeps
    /// separate Wire readers for outbound (<see cref="global::app.View.Out"/>) and store
    /// (<see cref="global::app.View.Store"/>) paths. Treating this as data on the reader
    /// (rather than AsyncLocal ambient state) keeps the storage-vs-wire decision visible
    /// at the construction site.
    /// </summary>
    public global::app.View View { get; }

    /// <summary>
    /// Whether sign-if-missing fires during the Write walk. True for every wire
    /// that crosses an actor boundary (the default). False for the snapshot
    /// durable-execution wire: a snapshot is internal in-process state replayed
    /// into the same actor, so signing it is both unnecessary and a side effect
    /// (it mutates the captured Data and needs writable identity I/O, which is
    /// absent headless). Read is unaffected — signatures already present still
    /// rehydrate. (Retained on the reader because the plang serializer's write
    /// side reads it off the same construction site.)
    /// </summary>
    public bool Sign { get; }

    /// <summary>The arrival of the signature over the whole content, given by the read that content came in; none for
    /// content from inside something else.</summary>
    internal global::app.type.item.signature.@this.Arrival? Arrival { get; init; }

    // The actor context a lazily-deferred value slot carries so it can
    // materialize through the reader registry on touch. Owned per-instance, like
    // View, set at the per-actor serializer's construction site.
    private readonly actor.context.@this _context;

    public Wire(global::app.View view, actor.context.@this context, bool sign = true)
    {
        View = view;
        Sign = sign;
        _context = context ?? throw new System.ArgumentNullException(nameof(context));
    }

    // Hard ceiling on nested Data depth. The schema reader recurses into a nested
    // Data through this reader, so the budget must apply cumulatively across the
    // whole read (security v1 F1: pre-auth StackOverflow DoS at ~500 levels,
    // ~11 KB payload). The AsyncLocal counter threads through every ReadCore
    // invocation so the budget bounds the C# call-stack recursion. 64 mirrors
    // STJ's default depth; throws JsonException past it so the catch in
    // plang.@this.DeserializeAsync turns it into a typed PlangDeserializeError 400
    // rather than a crash.
    private const int MaxReadDepth = 64;
    private static readonly AsyncLocal<int> _readDepth = new();

    // Entry read over OWNED bytes — a structured value slot is sliced from the buffer raw
    // (no DOM). The plang serializer's DeserializeAsync and the snapshot section read drive
    // this; the bytes ARE the buffer.
    public @this? ReadBuffered(byte[] bytes)
    {
        // the json reader checks no text it isn't asked for, and one asked for would read as replacement marks
        if (!System.Text.Unicode.Utf8.IsValid(bytes))
            throw new JsonException("the bytes are no utf-8, and plang's format is written in it");
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { MaxDepth = MaxReadDepth + Over(bytes) });
        reader.Read();
        return ReadCore(ref reader, bytes);
    }

    // How many levels lie over the value's record and aren't its own: the signatures under the outermost, one inside the
    // other, and the app's record when that holds them. No more than may be, so the reader that meets one more says so
    private int Over(byte[] bytes)
    {
        const int most = global::app.type.item.signature.list.@this.Max + 1;
        var probe = new Utf8JsonReader(bytes, new JsonReaderOptions { MaxDepth = MaxReadDepth + most });
        // the outermost is a level of the value's
        var count = -1;
        // whether the record right under the outermost was passed, and holds a signature
        bool isRecord = false, isHeld = false;
        while (count < most && probe.Read() && probe.TokenType == JsonTokenType.StartObject
            && probe.Read() && probe.TokenType == JsonTokenType.PropertyName && probe.ValueTextEquals(@this.WireSchema)
            && probe.Read() && probe.TokenType == JsonTokenType.String)
        {
            var isSignature = probe.ValueTextEquals(global::app.type.item.signature.@this.WireSchemaSignature);
            if (!isSignature && (isRecord || count != 0)) break;
            if (isSignature)
            {
                count += isRecord && !isHeld ? 2 : 1;
                isHeld = isRecord;
            }
            else isRecord = true;
            while (probe.Read() && probe.TokenType == JsonTokenType.PropertyName && !probe.ValueTextEquals("value"))
            {
                probe.Read();
                probe.Skip();
            }
            if (probe.TokenType != JsonTokenType.PropertyName) break;
        }
        return System.Math.Max(count, 0);
    }

    private @this? ReadCore(ref Utf8JsonReader reader, byte[]? buffer)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Expected StartObject for app.data.@this wire shape");

        if (_readDepth.Value >= MaxReadDepth)
            throw new JsonException(
                $"app.data.@this wire shape nested past MaxReadDepth ({MaxReadDepth}) — payload rejected to prevent stack overflow.");
        // @schema dispatch: probe a struct COPY of the reader for the first property's value
        // (the writer always emits @schema first), then hand the untouched reader to that
        // schema's reader — `data` reads the envelope, `signature` peels to the Data it holds. No
        // `if signature` special-case; the registry owns the layers.
        var probe = reader;
        probe.Read();
        string schema = @this.WireSchemaData;
        if (probe.TokenType == JsonTokenType.PropertyName && probe.GetString() == @this.WireSchema)
        {
            probe.Read();
            schema = probe.GetString() ?? @this.WireSchemaData;
        }

        _readDepth.Value++;
        try
        {
            // _context is non-null (born-in-ctor); the Store read routes through the typed wire
            // reader that binds nested typed entries. What nobody signed arrived under nothing.
            var jr = new global::app.type.item.kind.json.Reader(reader, buffer, View, _context)
                { Arrival = schema == global::app.type.item.signature.@this.WireSchemaSignature ? Arrival : null };
            var bodyData = global::app.data.schema.@this.Instance.Reader(schema).Read(ref jr);
            reader = jr.Inner;
            return bodyData;
        }
        finally
        {
            _readDepth.Value--;
        }
    }
}
