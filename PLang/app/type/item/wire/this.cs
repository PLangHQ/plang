namespace app.type.item.wire;

/// <summary>
/// A still-encoded slice of a larger document — raw text in the CAPTURE's encoding (a
/// <c>.pr</c> value slot), born holding the serializer that captured it. The capture passes
/// ITSELF; a wire never names a format — PLang stays serializer-independent (a bson <c>.pr</c>
/// slices bson; nothing here changes). Materializes through that serializer's reader; writes
/// back verbatim, byte-identical, in the view it was written for, so an untouched relay's signature still
/// verifies; in any other view it is decoded and the value writes itself. A string
/// TOKEN is decoded to bare content at capture (a plain <see cref="global::app.type.item.source"/>);
/// only a structured/number/bool/quoted slice rides here as its raw document bytes.
/// (Unrelated to the input/output channels.) Stores no context: decoding is a use, and the one
/// using it passes theirs.
///
/// <para>Its kind <c>plang</c> is plang's own format (<c>application/plang</c>): content that is a whole
/// Data, decoded whole by the transport.</para>
///
/// <para>A slice the builder marked a template is a <see cref="template"/>: it names its variables, not their
/// values, so outside what plang keeps (Store) it is decoded and its parts render, never relayed.</para>
/// </summary>
[global::app.Attributes.PlangType("wire")]
public class @this : global::app.type.item.source
{
    /// <summary>A still-encoded slice is plang's own machinery; no program names it.</summary>
    public static bool Internal => true;

    // The format that sliced this raw — an object reference, never a format name. Held since birth; the
    // read reaches it directly.
    private protected readonly kind.plang.@this _kind;

    // What the bytes were written for: the view the slice is read in when it is first touched.
    private protected readonly global::app.View _view;

    // An encoded slice is never parsed for its variables: the build's own holds what its row lists, any other
    // holds none (the source decides).
    public @this(string slice, global::app.type.@this type, kind.plang.@this reader, global::app.View view,
        IReadOnlyList<global::app.type.item.variable.@this>? variable = null, bool built = false)
        : base(slice, type, variable ?? [], built: built)
    {
        _kind = reader ?? throw new System.ArgumentNullException(nameof(reader));
        _view = view;
    }

    /// <summary>A wire born from <paramref name="value"/> written in <paramref name="view"/>, through plang's own format:
    /// the value as it stood, held as those bytes under its own type, so whatever carries it later carries exactly
    /// them. Its asker is <paramref name="context"/>.</summary>
    public static async System.Threading.Tasks.Task<@this> Of(global::app.type.item.@this value, global::app.View view,
        global::app.actor.context.@this context)
    {
        using var bytes = new System.IO.MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(bytes))
            await value.Output(new kind.plang.Writer(utf8, view, context));
        return new(System.Text.Encoding.UTF8.GetString(bytes.ToArray()), value.Type, context.App.type.list.Plang, view);
    }

    // A slice is no text: decoded, its parts render themselves (a %ref% leaf is the value it names).
    private protected override global::app.type.item.text.@this? Text(global::app.actor.context.@this context) => null;

    // The slice's own read keeps whose bytes they are, and what they were written for: a row nested in the build's
    // slice (a goal call's parameters) is the build's too, and one in a snapshot is read as a snapshot's. A value's class
    // knows no schema, and of its rows only the name of their type: the slice's type says the whole of it.
    internal override global::app.type.item.@this Read(actor.context.@this context)
        => _kind.Read(this, _view, context) is var value && Type.IsNested
            ? new global::app.type.schema.make.@this(context).Kept(value.Retype(Type)) : value;

    // What the slice's view needs loaded before it is read (a goal's .pr, in a snapshot).
    private protected override System.Threading.Tasks.Task<global::app.data.@this> Load(actor.context.@this context)
        => _view.Load(Type, (string)Raw, context);

    // The decoded value, with the caller's context: the kind owns the decode (one Parse, the same
    // value Value() materializes to); a kind that declines (csv, png) falls to the type reader.
    private protected global::app.type.item.@this Decoded(actor.context.@this context)
        => Parse(context) ?? Read(context);

    /// <summary>What the bytes were written for.</summary>
    internal global::app.View View => _view;

    // Whether the slice is written as it stands: what is being written says.
    private protected virtual System.Threading.Tasks.ValueTask<bool> Stands(global::app.type.format.IWriter writer)
        => writer.View.Pastes(this, writer.Context);

    // Its characters are plang's rows, which plain json doesn't show: there it is the value it stands for. Its bytes go
    // into json too for a template, shown as it was written, and for a type written in a view of its own (a snapshot),
    // which is how that one writes itself.
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.item.kind.json.Writer writer)
    {
        if (Pending(writer.Context) is { } value) await value.Output(writer);
        else if (Type.Template != null || Type.View is { } its && ReferenceEquals(its, _view)) writer.Raw((string)Raw);
        else await Write((global::app.type.format.IWriter)writer);
    }

    // Into plang's own format, in the view it was written for, the slice is pasted (a byte-identical relay, signatures
    // hold) — unless the one writing it out opened it, when it is the value it stands for.
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.item.wire.kind.plang.Writer writer)
    {
        if (Pending(writer.Context) is { } value) await value.Output(writer);
        else if (await Stands(writer)) writer.Raw((string)Raw);
        else await Write((global::app.type.format.IWriter)writer);
    }

    // Any other write is a USE: the slice decodes with the caller's context (what its view needs loaded first), and the
    // decoded value writes itself. A slice that doesn't read as its type is the write's error, saying why.
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        var loaded = await Load(writer.Context);
        if (!loaded.Success) throw new global::app.error.AppException(loaded.Error!);
        global::app.type.item.@this value;
        try { value = Decoded(writer.Context); }
        catch (System.Exception ex) when (ex is System.Text.Json.JsonException or System.FormatException
            or System.InvalidOperationException or System.NotSupportedException)
        {
            throw new global::app.error.AppException(Unread(ex, new global::app.data.@this("", this, context: writer.Context)));
        }
        await value.Output(writer);
    }

    /// <summary>One holding variables also answers by what is in it, a dict's entries and a list's elements, each as it is
    /// written and none of its variables read. A quoted text with a backslash in it is left to the written form.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> Holds(string quoted, actor.context.@this context)
        => await base.Holds(quoted, context)
            || HasVariable && !quoted.Contains('\\') && await Read(context).Holds(quoted, context);

    // Lowering an undecoded wire to CLR is a USE: graduate to the decoded value first (never hand
    // the ENCODED slice to a converter — the bug the inherited source.Clr would commit), then that
    // value lowers itself (a clr(json) → its kind's reflection read). The decode needs the asking
    // Data's context — the Data door passes it.
    internal override object? Clr(System.Type target, actor.context.@this? context)
        => context is null ? Clr(target) : Decoded(context).Clr(target);

    internal override object? Clr(System.Type target) => throw new global::app.error.AppException(new global::app.error.@this(
        "an undecoded wire lowers to CLR through its Data (Data.Clr) — decoding needs the caller's context.", "WireUndecoded", 400));

    // Read as another type, an undecoded wire is what it decodes to, read as tokens.
    internal override object? Read(global::app.type.reader.ITypeReader reader, string? kind,
                                   global::app.actor.context.@this context, global::app.View view)
        => Decoded(context).Read(reader, kind, context, view);

    /// <summary>What it is, never its characters: nobody has read them, so a secret may be in them.</summary>
    public override string ToString() => Type.ToString();

    // Re-declared, the slice is what its new declaration makes of it — a template only when marked one.
    internal override global::app.type.item.source Declared(global::app.type.@this type)
        => type.Make((string)Raw, _kind, _view, Variable, IsBuilt);
}
