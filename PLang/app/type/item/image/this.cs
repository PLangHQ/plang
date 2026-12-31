namespace app.type.item.image;

/// <summary>
/// PLang <c>image</c> value — a binary blob plus its MIME type, optionally
/// backed by a source <see cref="app.type.item.path.@this"/>.
///
/// <para><c>image</c> is the proving instance for format-asymmetric dispatch:
/// <c>serializer/Default.cs</c> renders base64 (json + plang); <c>text.cs</c>
/// renders a path placeholder; <c>protobuf.cs</c> renders raw bytes. The
/// per-(type, format) dispatch table picks the right one by writer.</para>
///
/// <para><c>Path</c> is a composed facet — an image MAY be backed by a file
/// (<c>image.Path.Exists</c> navigates the path through the typed-property
/// catalog), or it MAY be base64-decoded from memory (<c>Path = null</c>).
/// Routing key / serializer always stays <c>image</c>: no <c>path|image</c>
/// union. See plan/build-vs-runtime.md "composition, not union".</para>
/// </summary>
[global::app.Attributes.PlangType("image")]
[global::app.Attributes.Format("jpg", "image/jpeg", ".jpg", ".jpeg", Compressible = false)]
[global::app.Attributes.Format("png", "image/png", Compressible = false)]
[global::app.Attributes.Format("gif", "image/gif", Compressible = false)]
[global::app.Attributes.Format("bmp", "image/bmp", Compressible = false)]
[global::app.Attributes.Format("tif", "image/tiff", ".tif", ".tiff", Compressible = false)]
[global::app.Attributes.Format("svg", "image/svg+xml", Compressible = false)]
[global::app.Attributes.Format("webp", "image/webp", Compressible = false)]
[global::app.Attributes.Format("heic", "image/heic", Compressible = false)]
[global::app.Attributes.Format("ico", "image/x-icon", Compressible = false)]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.data.IKindValidatable, global::app.data.IStrictKindEnforcer,
    global::app.type.item.IEncode<@this>
{
    /// <summary>Image's formats written: an image value is its bytes (a path-backed one reads them first,
    /// through its own door), and a text of such a format is its characters. Any other value asks image to be born from it (a binding on image create or a
    /// provider may answer); when nothing makes an image of it, an error.</summary>
    public static async System.Threading.Tasks.Task<global::app.data.@this> Encode(System.IO.Stream stream,
        global::app.data.@this data, global::app.actor.context.@this context, global::app.View view,
        System.Text.Encoding? encoding, System.Threading.CancellationToken ct)
    {
        try { (data, view) = await view.Judge(data, context); }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        var value = await data.Value();
        if (!data.Success) return context.Error(data.Error!);
        if (value is not @this image)
        {
            // a text of one of image's formats (an svg a template rendered) is the picture itself, not where one is
            if (value is global::app.type.item.text.@this or global::app.type.item.sensitive.@this
                && value.Type.kind is { IsEmpty: false } kind && context.App.type.list[typeof(@this)].kind[kind.Name] != null)
                return await global::app.type.item.text.@this.Encode(stream, data, context, view, encoding, ct);
            var born = await context.App.type.list[typeof(@this)].Create(value, context, data.Name);
            if (born.Success && !born.Exits && born.Peek() is @this made) image = made;
            else return born.Success ? context.Error(new global::app.error.@this(
                $"%{data.Name}% holds a {data.Type?.Name ?? "value"}, not an image — nothing writes it as image content", "NoEncoder", 400))
                : born;
            // an image born from a location reads its bytes before they are written
            if (await image.Open(context) is { } unread) return context.Error(unread);
        }
        await stream.WriteAsync(image.Bytes, ct);
        await stream.FlushAsync(ct);
        return context.Ok();
    }

    public static string Shape => "string";

    // Null until loaded — a path-backed image reads nothing until first content
    // access. A bytes-backed image sets this in the constructor.
    private byte[]? _bytes;

    // Imprinted strict-kind requirement (from `as image/<kind> strict`). When
    // set, the content must sniff to this kind the moment bytes are present —
    // checked at the set for an already-loaded image, or at Value for a lazy
    // path-backed one, whose data then holds the error.
    private string? _requiredKind;

    /// <summary>
    /// The in-memory image bytes. For a path-backed image this is empty until
    /// <see cref="Value"/> has loaded the content (the lazy load is async
    /// because path reads pass through the actor permission gate — a sync getter
    /// must not block on I/O).
    /// </summary>
    [global::app.Out, global::app.Store]
    public byte[] Bytes => _bytes ?? System.Array.Empty<byte>();

    /// <summary>image's byte face — its loaded bytes, null until a path-backed image
    /// materializes at its Value door (the encode door loads first, which is right).</summary>
    public override byte[]? RawBytes => _bytes;

    /// <summary>The image's mime — asked of its kind (the kind carries its format's MIME), so there is one
    /// source: the image's own type. An image with no kind is opaque bytes.</summary>
    [global::app.Out, global::app.Store, global::app.LlmBuilder]
    public string Mime => Type.kind.Mime is { Count: > 0 } m ? m[0] : "application/octet-stream";

    /// <summary>An image writes its own form in every view; it never loads while it
    /// writes.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        // An image not read writes where it is — never empty bytes.
        if (_bytes == null && Path != null) { await Path.Output(writer); return; }
        writer.Bytes(Bytes, Type.kind);
    }

    /// <summary>Opened to be written out: a path-backed image loads its bytes through its own door (as the
    /// writer, past the path's auth gate, its strict kind checked).</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.error.@this?> Open(global::app.actor.context.@this context)
    {
        var loading = new global::app.data.@this("", this, context: context);
        await Value(loading);
        return loading.Error;
    }

    /// <summary>
    /// Source path. Set for a path-backed image (content lazy-loads from here)
    /// or as provenance for a bytes-backed one (network fetch, base64 decode);
    /// null when the image is purely in-memory. Carries the path's typed
    /// properties (<c>Exists</c>, <c>Relative</c>, …) when present.
    /// </summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Store]
    public global::app.type.item.path.@this? Path { get; init; }

    /// <summary>THE PURE CORE — an <c>image</c> passes through; a <c>byte[]</c> declared <c>as image</c> becomes the
    /// image its magic bytes name (the declaration is the ask), born holding the app's type of that kind, asked of
    /// <paramref name="context"/>'s types. A string source needs the scheme registry and lives in the courier below;
    /// anything else declines (<c>null</c>).</summary>
    public static @this? Create(object? raw, global::app.actor.context.@this context)
    {
        if (raw is @this self) return self;
        // A base64 → its DECODED bytes → an image (mime sniffed off the magic bytes). Before the
        // unwrap below: lowering a base64 to its payload STRING would then die in the scheme registry.
        if (raw is global::app.type.item.base64.@this b64)
            return b64.RawBytes is { } bts ? FromBytes(bts, context) : null;
        object? value = raw is global::app.type.item.@this rit ? rit.Clr<object>() : raw;
        return value is byte[] bytes ? FromBytes(bytes, context) : null;
    }

    /// <summary>The ICreate courier face — pass-through / byte[] via the core; a string is a path,
    /// made by path's own courier, and the image is held over it, holding what the step says: its kind as declared
    /// (<c>as image/gif</c>), else the one its extension names (a <c>.png</c> is <c>image&lt;png&gt;</c>), else none;
    /// strict as declared (<c>as image strict</c> over a <c>.png</c> is <c>{image, png, strict}</c>). A non-string
    /// source declines silently;
    /// a location path declines (an unregistered scheme, an empty one) lands its reason on <paramref name="data"/>.
    /// A strict declaration (<c>as image/png strict</c>) is the image's own: imprinted at birth, checked now when
    /// the bytes are in hand (a mismatch declines onto <paramref name="data"/>), else when they load.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        var context = data.Context;
        var image = Create(value, context);
        if (image == null && ((value as global::app.type.item.@this)?.Clr<object>() ?? value) is string
            && global::app.type.item.path.@this.Create(value, null, data) is { } path)
        {
            // the kind as declared, else the extension's; strict as declared
            var types = context.App.type.list;
            var named = type is { kind.IsEmpty: false } ? type
                : path.Kind(context) is { } extension && extension.Is("image") ? extension : types[typeof(@this)];
            image = new @this(path, type is { Strict: true } && !named.Strict
                ? types[new global::app.type.@this(named.Name, named.kind.IsEmpty ? null : named.kind.Name, strict: true), context]
                : named);
        }
        if (image == null || type is not { Strict: true, kind.IsEmpty: false }) return image;
        image.RequireStrictKind(type.kind.Name);
        if (image.Mismatch(image._bytes) is { } refused) { data.Fail(refused); return null; }
        return image;
    }

    // The strict kind the bytes break, as the program's error; null when they match, nothing is required, or there
    // are none.
    private global::app.error.@this? Mismatch(byte[]? bytes)
        => CheckStrictKind(bytes) is { ok: false } mismatch
        ? new global::app.error.@this(
            $"Strict kind mismatch: declared kind '{_requiredKind}'"
            + (mismatch.actualKind != null ? $" but content is '{mismatch.actualKind}'." : "."),
            "StrictKindMismatch", 400)
        : null;

    /// <summary>Bytes-backed, no source: the content is in hand (base64 decode, the wire), born holding
    /// <paramref name="type"/> — the app's <c>image&lt;kind&gt;</c> its maker names from the magic bytes or the
    /// wire, the plain image type when unknown. The mime is asked of that kind, not stored.</summary>
    public @this(byte[] bytes, global::app.type.@this type) : base(type)
        => _bytes = bytes ?? System.Array.Empty<byte>();

    /// <summary>
    /// Path-backed: a lazy handle. <c>.Path</c> is set and <b>nothing is read</b>
    /// — the content materializes from the path on the first <see cref="Value"/>.
    /// The proving instance for reference-fundamental laziness (audio/video follow
    /// the same shape). Born holding <paramref name="type"/>, the image type its maker names from the path's
    /// extension.
    /// </summary>
    public @this(global::app.type.item.path.@this path, global::app.type.@this type) : base(type)
    {
        Path = path ?? throw new System.ArgumentNullException(nameof(path));
        history.Add(path);   // born from a path → `is path` from its history
    }

    /// <summary>Path-backed with the content already read (the file read keeps images eager).</summary>
    public @this(byte[] bytes, global::app.type.item.path.@this path, global::app.type.@this type)
        : this(path, type)
        => _bytes = bytes ?? System.Array.Empty<byte>();

    /// <summary>Imprint the strict kind this image's content must match (from `as image/<kind> strict`).</summary>
    public void RequireStrictKind(string kind) => _requiredKind = kind;

    /// <summary>
    /// Materialize door — load the path-backed image's bytes into memory through the
    /// path's auth gate (once, cached in <c>_bytes</c>) and run the strict-kind check.
    /// A bytes-backed image is already loaded. <c>.Value()</c> is the uniform
    /// materialization for every reference fundamental, which is why the serializer
    /// needs no separate load pass; the sync <c>Bytes</c> getter then serves the cached
    /// bytes the leaf write emits. Failures (IO, strict mismatch) land on the data
    /// binding, answer absent.
    /// </summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        if (_bytes == null && Path != null)
        {
            var read = await Path.Bytes(data.Context);
            // The path's read error rides through WHOLE — its key, message and inner
            // exception — instead of being flattened into a bare-string IOException.
            if (!read.Success)
            {
                data.Fail(read.Error ?? new global::app.error.@this(
                    $"could not read image from '{Path}'.", "ImageReadFailed", 400));
                return data.Empty;
            }
            var bytes = (await read.Value())?.Value ?? System.Array.Empty<byte>();
            // Strict kind fires here, at byte-materialization — the set stayed lazy. Bytes that break it are not kept,
            // so each read is refused.
            if (Mismatch(bytes) is { } refused)
            {
                data.Fail(refused);
                return data.Empty;
            }
            _bytes = bytes;
        }
        else if (_bytes == null)
        {
            _bytes = System.Array.Empty<byte>();
        }
        return this;
    }

    /// <summary>
    /// Sniff the loaded bytes against the imprinted kind. Null when no strict
    /// kind was required or the bytes are not loaded yet (a lazy path-backed
    /// image defers enforcement to <see cref="Value"/>).
    /// </summary>
    public (bool ok, string? actualKind)? CheckStrictKind() => CheckStrictKind(_bytes);

    private (bool ok, string? actualKind)? CheckStrictKind(byte[]? bytes)
        => _requiredKind == null || bytes is not { Length: > 0 } ? null : ValidateKind(bytes, _requiredKind);

    // Its bytes, read first if they aren't; what can't be read says why, as a thrown program error.
    private async System.Threading.Tasks.ValueTask<byte[]> Read(global::app.actor.context.@this context)
    {
        if (await Open(context) is { } unread) throw new global::app.error.AppException(unread);
        return Bytes;
    }

    /// <summary>An image with no bytes is empty, read first if it isn't; one that can't be read says why, as a thrown
    /// program error.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context)
        => (await Read(context)).Length == 0;

    /// <summary>Two images are equal when their bytes are, each read first if it isn't; one that can't be read says why,
    /// as a thrown program error. They have no order. To .NET, which can't wait for a read, an image is the object it
    /// is.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(
        global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        if (other is not @this image) return await base.Order(other, context);
        var bytes = await Read(context);
        var against = await image.Read(context);
        return bytes.AsSpan().SequenceEqual(against)
            ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual;
    }

    public override async System.Threading.Tasks.Task<bool> AsBooleanAsync(global::app.actor.context.@this context)
    {
        // Truthiness without forcing a full load: in-memory bytes are truthy
        // when non-empty; a path-backed image is truthy when its resource exists
        // (existence probe, not a byte read — keeps the handle lazy).
        if (_bytes != null) return _bytes.Length > 0;
        if (Path != null)
        {
            var exists = await Path.Exists(context);
            return exists.Success && await exists.ToBooleanAsync();
        }
        return false;
    }

    /// <summary>An image not read yet is there when its path is; one whose bytes are held is there.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(
        global::app.actor.context.@this context)
        => _bytes == null && Path != null ? Path.Exists(context) : base.Exists(context);

    /// <summary>
    /// Sniffs the magic bytes of <paramref name="value"/> (a <c>byte[]</c>) for the image kind they name, and
    /// compares it to <paramref name="requiredKind"/>. Returns <c>(true, null)</c> on match,
    /// <c>(false, actualKind)</c> on mismatch; bytes no image kind names are <c>(false, null)</c>.
    /// </summary>
    public (bool ok, string? actualKind) ValidateKind(object value, string requiredKind)
    {
        // Sniff the realistic value shapes: raw byte[], or a loaded image
        // instance (read-lift) — read its own bytes, not the probe's empty ones.
        var bytes = value switch
        {
            byte[] b => b,
            @this img => img.Bytes,
            _ => Bytes
        };
        if (bytes == null || bytes.Length == 0) return (false, null);
        if (Sniff(bytes) is not { } actual) return (false, null);
        return string.Equals(actual, requiredKind, System.StringComparison.OrdinalIgnoreCase) ? (true, null) : (false, actual);
    }
}
