namespace app.type.item.serializer;

/// <summary>
/// Reader for the <c>item</c> shape encoded as <c>json</c>. Born-native names a json
/// payload of unknown shape <c>item</c> (the universal value), so a read of <c>.json</c>
/// stamps <c>{item, json}</c> and materializes through <c>(item, json)</c> here.
/// </summary>
public partial class json
{
    // The parser is born with the context it births values from — a parsed native
    // dict/list carries this context, so its entries/elements are born-with-context
    // when read. No threading: the context rides the parser, set once at construction.
    private readonly actor.context.@this _context;

    public json(actor.context.@this context) => _context = context;

    private const int Deepest = 128;

    /// <summary>
    /// Reads ONE value off an <see cref="app.type.format.IReader"/> — the open
    /// <c>item</c> slot's content. A value is never a Data: a root object is a dict and a root
    /// array a list, whatever their shape (the typed-entry rule belongs to a container's
    /// entries). A scalar streams directly off the pass — no DOM. Cursor lands on the value's
    /// last token, per the reader contract.
    /// </summary>
    internal object? Read<TReader>(ref TReader reader)
        where TReader : global::app.type.format.IReader, allows ref struct
        => reader.Peek() switch
        {
            global::app.type.format.TokenKind.Null => null,
            global::app.type.format.TokenKind.Bool => reader.Bool(),
            global::app.type.format.TokenKind.Number => reader.Number(),
            global::app.type.format.TokenKind.String => Stamped(reader.String(), reader.Source),
            _ => Parse(reader.RawValue(), reader.View, reader.Source),
        };

    /// <summary>
    /// Reads ONE container entry off an <see cref="app.type.format.IReader"/> into a raw
    /// slot (store raw, type on read) — a dict's / list's / snapshot's entries. In plang's own form an entry that is a
    /// typed value (<c>{type:{name,…}, value:…}</c>) or a <c>@schema:data</c> element IS a Data;
    /// any other object/array, and every one in plain json, is a native container. A scalar streams directly off the pass — no
    /// DOM. Cursor lands on the value's last token, per the reader contract.
    /// </summary>
    internal object? Entry<TReader>(ref TReader reader)
        where TReader : global::app.type.format.IReader, allows ref struct
        => reader.Peek() switch
        {
            global::app.type.format.TokenKind.Null => null,
            global::app.type.format.TokenKind.Bool => reader.Bool(),
            global::app.type.format.TokenKind.Number => reader.Number(),
            global::app.type.format.TokenKind.String => Stamped(reader.String(), reader.Source),
            _ => Entry(reader.RawValue(), reader.View, reader.Source),
        };

    private object? Entry(byte[] utf8, global::app.View view, global::app.type.item.source? source)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(utf8);
        return Slot(doc.RootElement, view, source, 0);
    }

    // A %ref% string slot in an authored container rides as a stamped text item (so the
    // template survives the container's fresh-per-read); a literal slot stays a raw scalar
    // (flagging it would change its canonicalization/signing). A runtime-ingest slot is
    // never a template (injection-safe). The text takes the variables its source holds.
    private object? Stamped(string s, global::app.type.item.source? source)
    {
        if (source?.Type.Template is not { } template) return s;
        var value = new text.@this(s, _context.App.type.list[typeof(text.@this)].Kinded(null, template), source.Variable);
        // one that holds a \% beside a slot that holds a variable is as it was written too: it takes the \ away itself
        return value.HasVariable || s.Contains(@"\%") ? value : s;
    }

    // A typed value WITHOUT the @schema layer marker — a dict/list entry's {type:{name,…}, value:…}
    // shape (a goal-call argument row, a config entry). The container knows its entries are typed
    // values, so this rides as a Data (the data reader reads type+value), no @schema needed.
    // Distinguished from a plain object by a structured `type` + a `value` sibling; a program's own dict with those
    // names is written with its row around it. Both the eager (Parse) and lazy (Slot) paths honour it — a nested
    // typed value materialises as a Data either way.
    private static bool IsTypedEntry(System.Text.Json.JsonElement element)
        => element.TryGetProperty("type", out var t)
           && t.ValueKind == System.Text.Json.JsonValueKind.Object
           && t.TryGetProperty("name", out _)
           && element.TryGetProperty("value", out _);

    // A json object carrying the @schema:"data" marker: a serialized Data, not a user map.
    private static bool IsDataMarked(System.Text.Json.JsonElement element)
        => element.ValueKind == System.Text.Json.JsonValueKind.Object
           && element.TryGetProperty(global::app.data.@this.WireSchema, out var s)
           && s.ValueKind == System.Text.Json.JsonValueKind.String
           && s.GetString() == global::app.data.@this.WireSchemaData;

    /// <summary>Whether <paramref name="value"/>, written as it stands, could be read back as a typed entry: a dict that
    /// has a row's names, whatever they hold, or bytes nobody has read that are one. The one that writes it keeps its row
    /// around it.</summary>
    internal bool IsRow(global::app.type.item.@this value)
    {
        if (value is not global::app.type.item.wire.@this { Raw: string raw })
            return value.Fields.Contains("type") && value.Fields.Contains("value");
        if (!raw.StartsWith('{')) return false;
        using var doc = System.Text.Json.JsonDocument.Parse(raw);
        return IsTypedEntry(doc.RootElement);
    }

    /// <summary>Whether <paramref name="element"/> of plang's own form is a row: a typed value, or a marked Data.</summary>
    internal bool IsRow(System.Text.Json.JsonElement element)
        => element.ValueKind == System.Text.Json.JsonValueKind.Object && (IsDataMarked(element) || IsTypedEntry(element));

    /// <summary>The container entry <paramref name="utf8"/> is, when it is a typed value (a Data row a
    /// list or dict wrote: <c>{type:{name,…}, value:…}</c>, or <c>@schema:data</c>) — read as that Data, as
    /// every nested entry reads; null for any other value, which the container's element type reads, and for every value
    /// of plain json, which has no <paramref name="source"/>. A row nested in the build's own bytes is the build's
    /// too.</summary>
    internal global::app.data.@this? Typed(byte[] utf8, global::app.View view, global::app.type.item.source? source)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(utf8);
        return Row(doc.RootElement, view, source);
    }

    // The Data an object element is when it is a typed value or a marked Data — read as every nested entry reads (in
    // the view of the read that holds it, of its source); null for any other element. Only plang's own form has rows, and
    // a read of it has a source: in plain json the names are the sender's own, and pick no type.
    private global::app.data.@this? Row(System.Text.Json.JsonElement element, global::app.View view, global::app.type.item.source? source)
        => source != null && IsRow(element)
            ? new global::app.data.reader.@this().Read(System.Text.Encoding.UTF8.GetBytes(element.GetRawText()), view, _context, source)
            : null;

    private object? Parse(byte[] utf8, global::app.View view, global::app.type.item.source? source)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(utf8);
        return Parse(doc.RootElement, view, source, 0);
    }

    /// <summary>
    /// THE json value parse — a deserialized System.Text.Json graph narrows to born-native items,
    /// once, at the parse leaf: every scalar leaf is its wrapper (string→text unless it carries a
    /// %ref%, number→number with the exact tower, true/false→bool, null→the null VALUE singleton);
    /// an object is a native dict, an array a native list. A value is never a Data — a typed /
    /// <c>@schema:data</c> element reconstructs as a Data only as a container's entry. This lives
    /// with the json reader — the parse belongs to the format, not to Data. A value parsed here is read for
    /// no source: a runtime ingest, its texts literal.
    /// </summary>
    internal object? Parse(object? value) => Parse(value, global::app.View.Out, null, 0);

    private object? Parse(object? value, global::app.View view, global::app.type.item.source? source, int depth)
    {
        if (depth > Deepest)
            throw new System.InvalidOperationException($"JSON nesting exceeds maximum depth ({Deepest})");

        if (value is System.Text.Json.JsonElement element)
        {
            return element.ValueKind switch
            {
                System.Text.Json.JsonValueKind.String => TextLeaf(element.GetString() ?? "", source),
                System.Text.Json.JsonValueKind.Number => number.@this.Parse(element.GetRawText())!,
                System.Text.Json.JsonValueKind.True => new @bool.@this(true, _context.App.type.list[typeof(@bool.@this)]),
                System.Text.Json.JsonValueKind.False => new @bool.@this(false, _context.App.type.list[typeof(@bool.@this)]),
                System.Text.Json.JsonValueKind.Null => _context.App.type.list["null"].Empty(_context),
                System.Text.Json.JsonValueKind.Undefined => _context.App.type.list["null"].Empty(_context),
                // A value object is a dict, whatever its shape — a Data rides only as a
                // container's entry (Slot, reached through the leaves for the children).
                System.Text.Json.JsonValueKind.Object => ObjectLeaf(element, view, source, depth),
                System.Text.Json.JsonValueKind.Array => ArrayLeaf(element, view, source, depth),
                _ => element,
            };
        }


        // System.Text.Json.Nodes DOM types (JsonObject/JsonArray/JsonValue)
        // round-trip through the JsonElement path so numeric/null/bool
        // semantics stay identical, with no duplicated walkers.
        if (value is System.Text.Json.Nodes.JsonNode jsonNode)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(jsonNode.ToJsonString());
            return Parse(doc.RootElement, view, source, depth);
        }

        return value;
    }

    // Store raw, type on read: a container holds its leaves as RAW CLR (scalar)
    // or a native sub-container — never a Data per element at rest. An element
    // types itself when something reads it (the container's normalize-on-read).
    // A `@schema:data`-marked element is the one place a Data rides — it carries
    // its own type/signature, so it reconstructs as a Data straight into the slot.
    private dict.@this ObjectLeaf(System.Text.Json.JsonElement element, global::app.View view, global::app.type.item.source? source, int depth)
    {
        // An authored container is born with its template mode so its `%ref%` leaves re-resolve
        // on read (dict.@this.Value → Resolve); a runtime-ingest read (no source) stays literal.
        var d = new dict.@this(_context.App.type.list[typeof(dict.@this)].Kinded(null, source?.Type.Template));
        foreach (var prop in element.EnumerateObject())
            d = d.Set(prop.Name, Slot(prop.Value, view, source, depth + 1));
        return d;
    }

    private list.@this ArrayLeaf(System.Text.Json.JsonElement element, global::app.View view, global::app.type.item.source? source, int depth)
    {
        var rows = new List<object?>(element.GetArrayLength());
        foreach (var item in element.EnumerateArray())
            rows.Add(Slot(item, view, source, depth + 1));
        return new list.@this(rows, _context.App.type.list[typeof(list.@this)].Kinded(null, source?.Type.Template));
    }

    // One container slot from a json token — raw scalar, native sub-container
    // (itself lazy), or a reconstructed Data for a marked element.
    private object? Slot(System.Text.Json.JsonElement element, global::app.View view, global::app.type.item.source? source, int depth)
    {
        if (depth > Deepest)
            throw new System.InvalidOperationException($"JSON nesting exceeds maximum depth ({Deepest})");
        return element.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => Stamped(element.GetString() ?? "", source),
            // a number: its raw text, read by number's one rule
            System.Text.Json.JsonValueKind.Number => number.@this.Parse(element.GetRawText()),
            System.Text.Json.JsonValueKind.True => true,
            System.Text.Json.JsonValueKind.False => false,
            System.Text.Json.JsonValueKind.Null => null,
            System.Text.Json.JsonValueKind.Undefined => null,
            System.Text.Json.JsonValueKind.Object => (object?)Row(element, view, source) ?? ObjectLeaf(element, view, source, depth),
            System.Text.Json.JsonValueKind.Array => ArrayLeaf(element, view, source, depth),
            _ => element.GetRawText(),
        };
    }

    // A %var% reference is an UNRESOLVED reference, not yet a typed value. In an authored
    // container (its source a template) it rides as a STAMPED text template so it re-resolves on
    // read; a runtime-ingest slot (no source) stays a raw string (injection-safe, and a bare
    // literal keeps its canonicalization). Only a plain literal with no %ref% is born native text.
    private object TextLeaf(string s, global::app.type.item.source? source)
    {
        // if/return, NOT a ternary: the common type of (string, text.@this)
        // would silently convert the wrapper back via text's implicit operator.
        if (source?.Type.Template != null)
        {
            // a template's text is the one a template slot makes
            if (Stamped(s, source) is text.@this value) return value;
        }
        else if (s.Contains('%') && new global::app.type.item.variable.parser.@this(s, _context.App.type.list).Variable.Count > 0)
            return s;
        return new text.@this(s, _context.App.type.list[typeof(text.@this)]);
    }
}
