namespace app.type.item.base64;

/// <summary>
/// PLang <c>base64</c> value — an encoded string payload, possibly content-tagged
/// (a data-url's mime rides as Kind). String face = the payload; byte face
/// (<see cref="RawBytes"/>) = the decoded bytes. NOT a binary subtype: binary is
/// raw bytes, base64 is an encoding.
/// </summary>
[global::app.Attributes.PlangType("base64")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "string";
    /// <summary>An image's bytes as text are its base64.</summary>
    public static bool Takes(global::app.type.@this other) => other.Is("image");

    // THE backing — private, per text's discipline. Null only while a held source
    // awaits its encode at the Value door.
    private string? _value;
    // The item to encode — held WHOLE at construction (laziness is state, not a
    // method); resolved once at the Value door then RELEASED (the encode is cached,
    // so nothing keeps the source's bytes alive). Null when born of a payload.
    private global::app.type.item.@this? _source;

    /// <summary>A payload, born holding <paramref name="type"/> — a data-url's mime rides as its kind.</summary>
    public @this(string value, global::app.type.@this type) : base(type) { _value = value; }
    private @this(global::app.type.item.@this source, global::app.type.@this type) : base(type) { _source = source; }

    // The same payload (or the same source still to encode), born holding the declared type.
    private @this(@this source, global::app.type.@this type) : base(type)
    {
        _value = source._value;
        _source = source._source;
    }

    /// <summary>
    /// The one string-parse home, shared by the pure core and the wire reader: a
    /// <c>data:&lt;mime&gt;;base64,&lt;payload&gt;</c> unwraps (the mime tail is the kind of the app's base64 type it
    /// is born holding); a bare string must BE valid base64 and is born holding <paramref name="type"/> — this is the
    /// validate door, never an encode.
    /// THROWS <see cref="System.FormatException"/> on anything malformed (no data.Fail
    /// in scope here; the born path's source.Value catch turns it into MaterializeFailed).
    /// </summary>
    internal static @this Parse(string raw, global::app.type.@this type, global::app.actor.context.@this context)
    {
        if (raw.StartsWith("data:", System.StringComparison.OrdinalIgnoreCase))
        {
            var comma = raw.IndexOf(',');
            if (comma < 5) throw new System.FormatException(
                "malformed data-url — no ',' separating header from payload.");
            var header = raw[5..comma];                       // e.g. image/gif;base64
            if (!header.EndsWith(";base64", System.StringComparison.OrdinalIgnoreCase))
                throw new System.FormatException(
                    "data-url is not ;base64-encoded — only base64 data-urls are a base64 value.");
            var payload = raw[(comma + 1)..];
            if (!System.Buffers.Text.Base64.IsValid(payload))
                throw new System.FormatException("data-url payload is not valid base64.");
            var mime = header[..^7];
            var slash = mime.IndexOf('/');
            var kind = slash >= 0 ? mime[(slash + 1)..] : null;
            return new @this(payload, kind is null or "octet-stream" ? type
                : context.App.type.list["base64"].Kinded(kind));
        }
        if (!System.Buffers.Text.Base64.IsValid(raw))
            throw new System.FormatException("not a valid base64 payload.");
        return new @this(raw, type);
    }

    /// <summary>THE PURE CORE — pass-through; a string parses (data-url or valid payload;
    /// malformed throws per the error policy). Serves comparison coercion; the courier
    /// below owns the encode semantics. A non-string declines (type mismatch, not an error).</summary>
    public static @this? Create(object? raw, global::app.type.@this type, global::app.actor.context.@this context)
    {
        if (raw is @this self) return self;
        object? value = raw is global::app.type.item.@this rit ? rit.Clr<object>() : raw;
        return value is string s ? Parse(s, type, context) : null;
    }

    /// <summary>The courier — <c>as base64</c> / a typed slot fed from memory ALWAYS ENCODES:
    /// any item is held whole and encodes at the Value door. The one exception is a string
    /// face holding a data-url — an explicit unwrap ask, not content to encode. A value that
    /// already IS base64 arrives typed via the reader, never through here.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        // a base64 is held as it is when it already is the declared type, else born again holding it
        if (value is @this self) return type is null || self.Is(type) ? self : new @this(self, type);
        if (type is null)
        {
            data.Fail(new global::app.error.@this("base64 is made only for a declared type.", "Base64ConversionFailed", 400));
            return null;
        }
        var s = value as string ?? (value as global::app.type.item.text.@this)?.ToString();
        if (s != null && s.StartsWith("data:", System.StringComparison.OrdinalIgnoreCase))
        {
            try { return Parse(s, type, data.Context); }
            catch (System.FormatException ex)
            {
                data.Fail(new global::app.error.@this(ex.Message, "Base64Invalid", 400));
                return null;
            }
        }
        // A raw CLR string (the entity door's leaf-retype lowers text before calling here)
        // has no door to defer to — content in hand, encode now.
        if (value is string raw)
            return new @this(System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(raw)), type);
        // ANY item — text, image, dict, binary — is held whole; ONE lazy path, the door encodes.
        if (value is global::app.type.item.@this it) return new @this(it, type);
        data.Fail(new global::app.error.@this(
            $"Cannot create base64 from {value?.GetType().Name ?? "null"}.", "Base64ConversionFailed", 400));
        return null;
    }

    /// <summary>
    /// The encode door. A held source materializes through ITS door, then encodes: its own
    /// byte face (<see cref="RawBytes"/>) when it has one, else its bare json wire via the
    /// actor's registered serializer, written for use: a secret, or one inside it, stops the encode. Once, cached —
    /// mirrors image's load-at-Value.
    /// </summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(
        global::app.data.@this data)
    {
        if (_value != null || _source == null) return this;
        var ready = await _source.Value(data);
        if (!data.Success) return data.Empty;
        byte[] bytes;
        if (ready.RawBytes is { } raw) bytes = raw;
        else
        {
            using var ms = new System.IO.MemoryStream();
            var carrier = new global::app.data.@this("", ready, context: data.Context);
            var json = await data.Context.App.type.list["item"].kind["json"]!.Encode(ms, carrier, data.Context, global::app.View.Use);
            if (!json.Success)
            {
                data.Fail(json.Error ?? new global::app.error.@this(
                    "could not serialize value for base64 encode.", "Base64EncodeFailed", 400));
                return data.Empty;
            }
            bytes = ms.ToArray();
        }
        _value = System.Convert.ToBase64String(bytes);
        _source = null;   // encoded + cached — let the source's bytes collect
        return this;
    }

    public override bool IsLeaf => true;
    /// <summary>A base64 still holding its source encodes it through its own door (<see cref="Value"/>) before it
    /// writes: a template writes <c>%b64%</c> in place through here, never through the Value door. The encode
    /// needs the caller's context; an encode that fails is refused, not written as an empty payload.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (_source != null)
        {
            var encoding = new global::app.data.@this("", this, context: writer.Context);
            await Value(encoding);
            if (encoding.Error is { } failed) throw new global::app.error.AppException(failed);
        }
        writer.String(_value ?? "");
    }

    public override string ToString() => _value ?? "";
    public override string? RawText => _value;

    /// <summary>base64's byte face IS its decoded bytes — the type's whole meaning
    /// (string face = encoded, byte face = decoded).</summary>
    public override byte[]? RawBytes => _value is { } v ? System.Convert.FromBase64String(v) : null;

    /// <summary>Empty payload (and nothing pending encode) is falsy.</summary>
    public override bool IsTruthy() => !string.IsNullOrEmpty(_value) || _source != null;

    /// <summary>A payload of no bytes is empty; one still to encode isn't known to be.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context)
        => new(string.IsNullOrEmpty(_value) && _source == null);

    /// <summary>CLR exit — a byte[] target gets the DECODED bytes; anything else the payload string.</summary>
    internal override object? Clr(System.Type target)
        => target == typeof(byte[]) && _value is { } v
            ? System.Convert.FromBase64String(v)
            : ClrConvert(_value, target);

    /// <summary>Between text (100) and binary (250): drives a text compare (payload identity,
    /// case-SENSITIVE — base64 is); binary drives byte equality (already works today: binary's
    /// core decodes our payload string after the unwrap).</summary>
    public override int Rank => 200;

    /// <summary>Payload identity, ordinal. A non-coercible/malformed other is Incomparable,
    /// not an error — the compare-local catch per the error policy.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(
        global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        var b = other as @this;
        if (b is null)
        {
            try { b = Create(other, context.App.type.list[typeof(@this)], context); }
            catch (System.FormatException) { return new(global::app.data.Comparison.Incomparable); }
        }
        if (b?._value is null || _value is null) return new(global::app.data.Comparison.Incomparable);
        var c = string.CompareOrdinal(_value, b._value);
        return new(c < 0 ? global::app.data.Comparison.Less
                 : c > 0 ? global::app.data.Comparison.Greater
                 : global::app.data.Comparison.Equal);
    }
}
