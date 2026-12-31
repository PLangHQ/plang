namespace app.type.item.content;

/// <summary>
/// A reference to content somewhere else — a <c>file</c>, a <c>url</c>: a location plus content read lazily.
/// The reference is born unread; its bytes are sampled once, through the location's gate, with their format;
/// its value is that sample decoded by the format, and the holding <c>Data</c> narrows to the content on first
/// examination. The location surface never reads. A program never names it: the types hold it, internal, by
/// its word <c>content</c>.
/// </summary>
[global::app.Attributes.PlangType("content")]
public abstract class @this : global::app.type.item.@this
{
    /// <summary>plang's own base for file and url, never offered as a type.</summary>
    public static bool Internal => true;

    /// <summary>A reference's facts are its own public members, read without decoding its content (<c>!path</c>,
    /// <c>!host</c>), one that needs the asker (<c>!size</c>) asked with the binding's context, and its format
    /// (<c>!kind</c>), which the value it narrows to doesn't have. Who signed the content (<c>!signature</c>), who sent it
    /// (<c>!sender</c>) and what it came encrypted with (<c>!encryption</c>) are the facts in it: it is decoded for the ask,
    /// once for every later use, and nothing of it lands on <paramref name="parent"/>. Content that can't be read, or whose
    /// signature doesn't hold, answers its error; content that carries none, null. A fact that isn't the reference's but
    /// its content's by its format (a csv's <c>!count</c>) opens the content, as a dot does.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Fact(string key, global::app.data.@this parent)
    {
        if (string.Equals(key, nameof(global::app.data.@this.Signature), System.StringComparison.OrdinalIgnoreCase))
        {
            var read = await Decoded(parent.Context);
            if (!read.Success) return parent.Context.Error(read.Error!);
            return read.Signature is { } signature ? new global::app.data.@this(key, signature, parent: parent) : null;
        }
        if (string.Equals(key, nameof(global::app.data.@this.Sender), System.StringComparison.OrdinalIgnoreCase))
        {
            var read = await Decoded(parent.Context);
            if (!read.Success) return parent.Context.Error(read.Error!);
            return read.Sender is { } sender ? new global::app.data.@this(key, sender, parent: parent) : null;
        }
        if (string.Equals(key, nameof(global::app.data.@this.Encryption), System.StringComparison.OrdinalIgnoreCase))
        {
            var read = await Decoded(parent.Context);
            if (!read.Success) return parent.Context.Error(read.Error!);
            return read.Encryption is { } encryption ? new global::app.data.@this(key, encryption, parent: parent) : null;
        }
        if (string.Equals(key, nameof(global::app.data.@this.Kind), System.StringComparison.OrdinalIgnoreCase))
            return Type.kind is { IsEmpty: false } kind ? new global::app.data.@this(key, kind.Name, parent: parent) : null;
        const System.Reflection.BindingFlags Public = System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase;
        if (GetType().GetProperty(key, Public) is { } property)
            return new global::app.data.@this(key, property.GetValue(this), parent: parent);
        // one that needs the asker answers a Data: it is waited for, and its answer, an error or a question too, is the fact
        if (GetType().GetMethod(key, Public, binder: null, types: [typeof(global::app.actor.context.@this)], modifiers: null) is { } asks
            && asks.ReturnType is { IsGenericType: true } returns && returns.GetGenericTypeDefinition() == typeof(System.Threading.Tasks.Task<>)
            && typeof(global::app.data.@this).IsAssignableFrom(returns.GetGenericArguments()[0]))
        {
            var asked = (System.Threading.Tasks.Task)asks.Invoke(this, [parent.Context])!;
            await asked;
            var answer = (global::app.data.@this)returns.GetProperty("Result")!.GetValue(asked)!;
            return answer.Success && !answer.Exits ? new global::app.data.@this(key, answer.Peek(), parent: parent) : answer;
        }
        // none of its own: a fact of what it holds (a csv's !count), read for only when the type its format says has it. A
        // whole Data may bring anything, and what it brings is on the binding once it is open
        if (!IsData && await Type.kind.type(parent.Context).Empty(parent.Context).Fact(key, parent) is null) return null;
        var value = await parent.Value();
        if (!parent.Success) return parent;
        return value is @this ? null : await value.Fact(key, parent);
    }

    /// <summary>The location — owns scheme, auth gate, stat and fetch.</summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Store, global::app.Snapshot]
    public global::app.type.item.path.@this Path { get; }

    // The sample: the raw bytes and the format they are in, taken together once. Null until the content is
    // first asked for.
    private byte[]? _bytes;
    private global::app.type.kind.@this? _format;

    /// <summary>A reference at <paramref name="path"/>; <paramref name="context"/> is the creator's, used once to
    /// name the kind and not kept. <paramref name="template"/> is a birth fact: the programmer asked for the
    /// content's variables to be filled (<c>read … resolve variables</c>) — its text content is born a template
    /// and renders itself at use. <paramref name="clr"/> is the concrete reference type (file, url). Born holding the
    /// app's entry for <paramref name="clr"/> paired with the app's kind its path's format is (a <c>.json</c> file
    /// holds item's json kind) — both the app's objects; only the pairing is per value, as an element kind's is.
    /// The list keeps no pairing: it keys its types by entry, not by (entry, kind object).</summary>
    protected @this(System.Type clr, global::app.type.item.path.@this path, global::app.actor.context.@this context, global::app.type.item.template.kind.@this? template)
        : this(clr, path, context.App.type.list, template) { }

    /// <summary>A reference at <paramref name="path"/>, its type and kind named among <paramref name="types"/> — all the
    /// creator's context is asked for, so a maker that holds no asker (a goal's .pr) makes one from its own types.</summary>
    protected @this(System.Type clr, global::app.type.item.path.@this path, global::app.type.list.@this types, global::app.type.item.template.kind.@this? template)
        : base(types[clr] is var entry
               && (path.Kind(types) is { IsNull: false, kind: { IsEmpty: false } k } ? k : null) is var kind
               && (kind != null || template != null)
            ? new global::app.type.@this(entry, kind, false, template)
            : types[clr])
    {
        Path = path ?? throw new System.ArgumentNullException(nameof(path));
        // Born from a path — its type joins this value's history, so `is path` answers from the chain.
        history.Add(path);
    }

    /// <summary>Never final — its door loads the content it references.</summary>
    internal override bool IsFinal => false;

    /// <summary>True once the content is in memory (the reference was examined).</summary>
    public bool IsLoaded => _bytes != null;

    // Whether its content, decoded, holds no variable — a fact of the sample, known once it is decoded.
    private bool _plain;

    /// <summary>A reference marked a template whose content holds variables answers a render, which depends on
    /// what they hold at each use — never kept (the reference stays; its bytes are sampled once). Content holding
    /// none (a template whose text names only what it may not fill) renders the same every time: kept once
    /// opened, as unmarked content is.</summary>
    public override bool Cacheable => (Type.Template == null || _plain) && base.Cacheable;

    /// <summary>The format the sampled bytes are in, as the <paramref name="read"/> that fetched them tells — by
    /// default the path's.</summary>
    protected virtual System.Threading.Tasks.ValueTask<global::app.type.kind.@this> Format(
        global::app.data.@this read, global::app.actor.context.@this context)
        => new(context.App.type.list.Mime(Path.Mime(context).ToString()));

    /// <summary>
    /// The value door — the sample decoded by its format, handed this reference's template, answering with the
    /// CONTENT's own instance (a json file answers as its json host), this reference stamped as its prior.
    /// Single storage: the decoded value is the one copy. A read or decode failure lands on the
    /// <paramref name="data"/> binding whole — its key, message and inner exception — and the answer is absent.
    /// </summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        var read = await Decoded(data.Context);
        if (!read.Success) { data.Fail(read.Error!); return data.Empty; }
        // the decoded value says whether it holds variables (born holding only what its origin allows)
        _plain = !read.Peek().HasVariable;
        // what the decode answers — a template's render at this use, which its Data never keeps
        var answer = await read.Value();
        if (!read.Success) { data.Fail(read.Error!); return data.Empty; }
        // the binding takes what came with the read (a whole Data's format brings its signature and properties)
        data.Carry(read);
        // each binding its own copy of what came with it: the read is every holder's of this reference, and a property
        // set on one variable is that variable's
        if (read.Carried is { } carried) data.Attachment = carried.Copy();
        if (answer == null || ReferenceEquals(answer, this)) return this;
        answer.history.Add(this);
        return answer;
    }

    // The decode of the sample, once: the one in flight or done, null until first asked and after one that failed.
    private System.Threading.Tasks.Task<global::app.data.@this>? _decoding;

    /// <summary>The sample, read whole, decoded by its format once and kept, its value not opened: what a read asks
    /// to check the content (a signature proves every byte) and where the value door starts, so a first use neither
    /// decodes again nor counts a nonce twice. Askers at once share the first asker's decode, its context and its
    /// cancellation, so a cancelled first asker ends the decode for all of them. A failure is the answer, never kept: the
    /// next ask reads again after a failed read, and decodes the same bytes again after a failed decode.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Decoded(global::app.actor.context.@this context)
    {
        if (System.Threading.Volatile.Read(ref _decoding) is { } decoding) return await decoding;
        var mine = new System.Threading.Tasks.TaskCompletionSource<global::app.data.@this>(
            System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        if (System.Threading.Interlocked.CompareExchange(ref _decoding, mine.Task, null) is { } other) return await other;
        try
        {
            var decoded = await Decode(context);
            if (!decoded.Success) System.Threading.Interlocked.CompareExchange(ref _decoding, null, mine.Task);
            mine.SetResult(decoded);
            return decoded;
        }
        catch (System.Exception ex)
        {
            System.Threading.Interlocked.CompareExchange(ref _decoding, null, mine.Task);
            mine.SetException(ex);
            throw;
        }
    }

    // The sample read through the path's gate, then decoded by its format
    private async System.Threading.Tasks.Task<global::app.data.@this> Decode(global::app.actor.context.@this context)
    {
        var sample = await Content(context);
        if (Refusal(sample) is { } refusal) return context.Error(refusal);
        return await _format!.Decode(Bytes, context, template: Type.Template, origin: Path);
    }

    // Why the content isn't here: the read's error, or a question that waits for its answer. A use of the value can't hand
    // a question on, so it is refused as the gate refuses. Null when the content was read.
    private global::app.error.@this? Refusal(global::app.data.@this sample)
        => sample.Error ?? (sample.Exits ? new global::app.error.PermissionDenied(Path, global::app.type.item.path.verb.read) : null);

    /// <summary>The raw bytes, sampled once through the path's gate with their format; a later ask serves them
    /// from memory.</summary>
    public async System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.binary.@this>> Content(global::app.actor.context.@this context)
    {
        if (_bytes != null) return context.Ok<global::app.type.item.binary.@this>(new global::app.type.item.binary.@this(_bytes, context.App.type.list[typeof(global::app.type.item.binary.@this)]));
        var read = await Path.Bytes(context);
        if (!read.Success || read.Exits) return read;
        _format = await Format(read, context);
        _bytes = (await read.Value())?.Value ?? System.Array.Empty<byte>();
        return read;
    }

    /// <summary>Raw content as text (renderers; UTF-8).</summary>
    public string ContentText() => System.Text.Encoding.UTF8.GetString(_bytes ?? System.Array.Empty<byte>());

    /// <summary>In-memory raw bytes; empty until the content was sampled.</summary>
    public byte[] Bytes => _bytes ?? System.Array.Empty<byte>();

    /// <summary>The content's bytes, once sampled, when its format is bytes and nothing more (a zip, a file of no known
    /// format), a template or not: bytes have nothing a variable fills. Null for content that is a typed value (json, an
    /// image).</summary>
    public override byte[]? Plain
        => _bytes != null && (_format?.Owner is not { } owner || owner.ClrType == typeof(global::app.type.item.binary.@this)) ? _bytes : null;

    /// <summary>Display is the location — content never leaks through ToString.</summary>
    public override string ToString() => Path.ToString();

    // Whether the bytes are a whole Data (plang's own format, as they were read, or as the path says before): the content is
    // the value in it, and the signed document around that is only how it was kept.
    private bool IsData => (_format ?? Type.kind) is global::app.type.item.wire.kind.plang.@this;

    /// <summary>Opened to be written out: the content is sampled through the location's gate, so its write is
    /// the content, not the location.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.error.@this?> Open(global::app.actor.context.@this context)
    {
        var sample = await Content(context);
        if (Refusal(sample) is { } refusal) return refusal;
        return IsData ? (await Decoded(context)).Error : null;
    }

    /// <summary>Whether its place holds something, its content never read.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(
        global::app.actor.context.@this context)
        => Path.Exists(context);

    /// <summary>A reference writes its content once sampled, as what its format makes of its bytes, unread (json
    /// content pastes into json; any other is bytes of its format, the writer deciding how they look); a whole Data, as
    /// the value it holds; one marked a template, as what its text is filled in to; unsampled, its location.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (!IsLoaded) { writer.String(ToString()); return; }
        if (IsData)
        {
            var read = await Decoded(writer.Context);
            if (!read.Success) throw new global::app.error.AppException(read.Error!);
            await read.Output(writer);
            return;
        }
        // text with no % in it, and bytes that are no text, have nothing to fill in
        if (Type.Template != null && Plain == null && Bytes.AsSpan().Contains((byte)'%'))
        {
            var read = await Decoded(writer.Context);
            if (!read.Success) throw new global::app.error.AppException(read.Error!);
            if (read.Peek().Peek() is not byte[])
            {
                // one that holds variables is the view's to write, by the variables of who writes it; any other is its value
                var value = read.Peek().HasVariable ? read.Peek() : await read.Value();
                if (!read.Success) throw new global::app.error.AppException(read.Error!);
                await writer.View.Write(value, writer);
                return;
            }
        }
        var format = _format ?? Type.kind;
        await format.Make(Bytes, writer.Context.App.type.list.Of(format, writer.Context), Path).Output(writer);
    }
}
