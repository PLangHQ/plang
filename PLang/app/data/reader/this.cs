using System.Collections.Generic;
using System.Text.Json;
using Data = global::app.data.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Properties = global::app.data.Properties;

namespace app.data.reader;

/// <summary>
/// The <c>@schema:data</c> reader — reads a Data wire object <c>{name, type, value,
/// properties}</c> into a Data. The read counterpart of the Data writer: a value defers to a
/// lazy <c>source</c> (captured raw off the reader, materialized through its type's reader on
/// first touch), so this only assembles the row. Stateless — the read's view, asker and source are the reader's,
/// as for the type readers.
/// </summary>
public sealed class @this : global::app.data.schema.ISchemaReader
{
    public string Schema => "data";

    // Reads through the IReader abstraction (json.Reader). The reader carries the owned bytes
    // (entry path) so a structured value slices raw off the buffer with no DOM; the goal.call
    // TEMP dips to the inner reader for its STJ JsonConverter — the rest is format-agnostic.
    // Bytes entry — a caller with the value's own verbatim bytes (a shape-layer host read
    // handing a param subtree) reads a Data without knowing this reader's format. json (the
    // format) is owned here, not leaked to the caller. The bytes are this reader's own encoding.
    public Data Read(byte[] raw, global::app.View view, global::app.actor.context.@this context,
        global::app.type.item.source? source = null)
    {
        var utf8 = new System.Text.Json.Utf8JsonReader(raw);
        utf8.Read();
        // Own the buffer so a wire slot's Slice() gets a verbatim span (not a JsonDocument
        // round-trip) on this host-carrier subtree entry too.
        var reader = new global::app.type.item.kind.json.Reader(utf8, raw, view, context, source);
        return Read(ref reader);
    }

    /// <summary>The one read — the Data is born with the reader's asker.</summary>
    public Data Read(ref global::app.type.item.kind.json.Reader reader)
    {
        // what arrived is this record's value: a record in any field of it is read under no signature
        var record = reader with { Arrival = null };
        var data = Read(ref record, reader.Arrival);
        reader.Inner = record.Inner;
        return data;
    }

    private Data Read(ref global::app.type.item.kind.json.Reader reader, global::app.type.item.signature.@this.Arrival? arrival)
    {
        var context = reader.Context;
        string name = "";
        global::app.type.@this? typeRef = null;
        Properties? properties = null;
        global::app.type.item.property.list.@this? property = null;
        // The value slot — a lazy source (content or wire) or an eagerly-read item (goal.call);
        // a source IS an item, so one local carries every arm. Its bytes are held until the row
        // closes: the "variable" list written after it is what the value is born with.
        global::app.type.item.@this? value = null;
        byte[]? raw = null;
        // The value as somebody signed it: their layer, whole
        byte[]? layer = null;
        IReadOnlyList<global::app.type.item.variable.@this>? variables = null;
        Encryption? encryption = null;

        // the fields the record has said, a bit each
        var said = 0;

        // What a record says is taken only in a view that writes it; anywhere else the field is nobody's, whoever signed it
        reader.BeginObject();
        while (reader.NextName(out var key))
        {
            var field = key.ToLowerInvariant();
            var bit = field switch
            {
                Data.WireSchema => 1, "name" => 2, "type" => 4, "value" => 8, "variable" => 16, "properties" => 32,
                "property" => 64, Encryption.Schema => 128, inside.@this.Name => 256, _ => 0
            };
            // two readers could each take another one
            if ((said & bit) != 0)
                throw new global::app.error.DeclinedException(new global::app.error.@this(
                    $"a record says each field once, and here '{field}' is said twice", "SignatureInvalid", 400));
            said |= bit;
            switch (field)
            {
                case "name":
                    name = reader.Null() ? "" : reader.View.Name(new Data(reader.String(), context: context)) ?? "";
                    break;
                case "type":
                    // The type is the structured entity {name, kind?, strict?}. A bare string
                    // form (type:"string") is invalid; throw so a stale .pr
                    // surfaces loudly. The entity reads through its own reader (the `type`
                    // reader, like any other value) — context stamped there.
                    if (reader.Peek() == global::app.type.format.TokenKind.String)
                        throw new JsonException(
                            $"invalid .pr schema: 'type' must be an object {{name, ...}}, not the bare string "
                            + $"\"{reader.String()}\" (value slot '{(string.IsNullOrEmpty(name) ? "(unnamed)" : name)}').");
                    typeRef = reader.Null()
                        ? null
                        : reader.View.Reader(context.App.type.list["type"], null, context)
                              .Read(ref reader, null)
                          as global::app.type.@this;
                    break;
                case "value":
                    // The null citizen is written without a type: its value is null.
                    if (typeRef is not { IsNull: false } && reader.Null())
                    {
                        value = context.App.type.list["null"].Empty(context);
                        break;
                    }
                    // the layer somebody signed, which says the value's type itself: only right under the signature that
                    // arrived, or one that is a value. The signature's reader says so, never the view, which says nothing
                    // of who sent these bytes
                    if (typeRef is not { IsNull: false } && arrival != null && IsSigned(reader))
                    {
                        layer = reader.Slice();
                        break;
                    }
                    // Loud, never a guess — plang is strongly typed. The build's retry hands this
                    // message to the LLM, so it says what every row must carry.
                    if (typeRef is not { IsNull: false }) throw new UntypedValueException(name, reader.RawValue());
                    raw = reader.Slice();
                    break;
                case "variable" when reader.View.Keeps:
                    variables = new global::app.type.item.variable.serializer.Entry().Read(ref reader);
                    break;
                // what is about the value: only what plang keeps says it (a run, whose type has a view of its own, and a row
                // of its store)
                case "properties" when (typeRef?.View ?? reader.View).Keeps:
                    properties = Properties.Read(ref reader);
                    break;
                case "property":
                    // the properties a program added to the value: the list reads itself
                    property = global::app.type.item.property.list.@this.Read(ref reader);
                    break;
                // what the value came encrypted with: only what plang keeps says it (a run at rest, a row of its store)
                case Encryption.Schema when reader.View.Keeps:
                    encryption = global::app.data.schema.@this.Instance.Reader(Encryption.Schema).Read(ref reader).Encryption;
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }
        reader.EndObject();
        if (layer != null)
        {
            // what the value is, the layer says alone
            if (property != null || variables != null || (said & 4) != 0)
                throw new global::app.error.DeclinedException(new global::app.error.@this(
                    "beside a signed layer a record says only the name, what is about the value and what it came encrypted with",
                    "SignatureInvalid", 400));
            // read as what crosses, whatever this record is read in: nothing in their bytes says what only plang keeps
            var utf8 = new System.Text.Json.Utf8JsonReader(layer, isFinalBlock: true, new JsonReaderState(reader.Inner.CurrentState.Options));
            utf8.Read();
            var json = new global::app.type.item.kind.json.Reader(utf8, layer, global::app.View.Out, context, reader.Source);
            var signed = global::app.data.schema.@this.Instance.Reader(global::app.type.item.signature.@this.WireSchemaSignature).Read(ref json);
            signed.Name = name;
            signed.Encryption ??= encryption;
            // what is about the value is put on it once the signatures are checked
            return signed;
        }
        if (raw != null)
        {
            // An authored row marked a template names its variables; one without the list is an older
            // .pr (rebuild), never parsed on load.
            if (reader.View.Keeps && reader.Source?.Type.Template != null && typeRef!.Template != null && variables == null)
                throw new global::app.error.PrFormatOutdatedException($"'{name}' is a template without its variable list", reader.Source);
            // The value as written is a source of its own: its row's type and variables, whose bytes these are the
            // read's. Its slice is read with it as the source.
            var slot = new global::app.type.item.source(raw, typeRef!, variables, reader.Source?.Origin, reader.Source?.IsBuilt ?? false);
            var utf8 = new System.Text.Json.Utf8JsonReader(raw);
            utf8.Read();
            var json = new global::app.type.item.kind.json.Reader(utf8, raw, reader.View, context, slot);
            value = typeRef!.Read(ref json);
        }
        if (value != null)
        {
            // One arm: goal.call (eager), a content source, or a wire — all items. A value Data is
            // born WITH the read context: source/wire materialization renders templates and
            // resolves %refs% against data.Context. CleanName handles the name. A Data received holding
            // an error is that failure (a failed result written out writes its error), so the step that
            // reads it fails and its on error runs.
            var d = value is global::app.error.@this received
                ? new Data(name, context: context) { Error = received }
                : new Data(name, value, context: context);
            d.Encryption = encryption;
            if (properties != null || property != null) d.Attachment = new(properties, property);
            return d;
        }
        // No value slot — a typed absence under its declared type (the absence the type's own
        // door makes for a null raw), born with the same context as a value.
        var typedNull = typeRef is { IsNull: false }
            ? new Data(name, new global::app.type.item.@null.@this(typeRef), context: context)
            : new Data(name, (object?)null, context: context);
        typedNull.Encryption = encryption;
        if (properties != null || property != null) typedNull.Attachment = new(properties, property);
        return typedNull;
    }

    // Whether what the reader is at is a signature's layer
    private bool IsSigned(global::app.type.item.kind.json.Reader probe)
        => probe.Peek() == global::app.type.format.TokenKind.Object && probe.NextName(out var first) && first == Data.WireSchema
           && probe.Peek() == global::app.type.format.TokenKind.String
           && probe.String() == global::app.type.item.signature.@this.WireSchemaSignature;
}

/// <summary>A value row that carries no type — plang is strongly typed, so this is loud, never a
/// guess. The build's retry hands this message to the LLM, so it says what every row must carry.</summary>
public sealed class UntypedValueException : JsonException
{
    public UntypedValueException(string name, byte[] raw) : base(Message(name, raw)) { }

    private static new string Message(string name, byte[] raw)
    {
        var preview = System.Text.Encoding.UTF8.GetString(raw);
        if (preview.Length > 120) preview = preview[..120] + "…";
        var slot = string.IsNullOrEmpty(name) ? "(unnamed)" : name;
        return $"property '{slot}' has no type. Every property carries its type — "
            + $"{{\"name\": \"{slot}\", \"type\": {{\"name\": \"text\"}}, \"value\": …}}, "
            + $"the type as the menu declares it ('item' where it is open). Value was: {preview}";
    }
}
