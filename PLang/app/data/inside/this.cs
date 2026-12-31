using Hop = global::app.type.item.variable.code.Hop;
using Index = global::app.type.item.variable.code.Index;
using Property = global::app.type.item.variable.code.Property;
using Data = global::app.data.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;

namespace app.data.inside;

/// <summary>
/// What is about the values inside one somebody signed (<c>%order.lines[0]!note%</c>): their bytes have no place for it, so
/// the app's own record says it beside their layer, a row for each value, found by its path:
/// <code>
/// "inside":[{"path":[{"property":"lines"},{"index":{"number":0}}],"properties":{"note":"sold out"}}]
/// </code>
/// A path is a variable's own steps, only members and literal keys, so one that is read never runs or reads anything.
/// </summary>
internal sealed class @this
{
    /// <summary>Its field in the record.</summary>
    internal const string Name = "inside";

    // no value is written deeper, so no path is longer
    private const int Deepest = 64;

    private readonly System.Collections.Generic.List<(Hop Path, Data Data)> _row = [];
    private readonly global::app.actor.context.@this _context;

    // what the record says about its own value
    private readonly Properties? _properties;

    /// <summary>What is about the values inside <paramref name="data"/>, found by walking the rows of what has been opened:
    /// a part nobody opened has nothing about it.</summary>
    internal @this(Data data, global::app.actor.context.@this context)
    {
        _context = context;
        Find(data, []);
    }

    /// <summary>What <paramref name="record"/>, bytes of the app's own that were checked and that it wrote in
    /// <paramref name="view"/>, says about its value and those inside it.</summary>
    internal @this(byte[] record, global::app.View view, global::app.actor.context.@this context)
    {
        _context = context;
        var utf8 = new System.Text.Json.Utf8JsonReader(record, new System.Text.Json.JsonReaderOptions { MaxDepth = int.MaxValue });
        utf8.Read();
        var reader = new global::app.type.item.kind.json.Reader(utf8, record, view, context);
        reader.BeginObject();
        while (reader.NextName(out var field))
        {
            if (field.Equals("properties", System.StringComparison.OrdinalIgnoreCase))
            {
                _properties = Properties.Read(ref reader);
                continue;
            }
            if (!field.Equals(Name, System.StringComparison.OrdinalIgnoreCase))
            {
                reader.Skip();
                continue;
            }
            reader.BeginArray();
            while (reader.NextElement()) _row.Add(Row(ref reader));
            reader.EndArray();
        }
        reader.EndObject();
    }

    /// <summary>Whether nothing is said.</summary>
    internal bool IsEmpty => _row.Count == 0;

    // A run is written with what is about it, and about what is in it, in its own bytes
    private void Find(Data data, System.Collections.Immutable.ImmutableList<global::app.type.item.@this> path)
    {
        if (path.Count >= Deepest || data.Type?.View != null || data.Peek().Rows(_context) == null) return;
        foreach (var (key, row) in data.Peek().EnumerateItems(_context))
        {
            var at = path.Add(key.Peek());
            if (row.Type?.View == null && (row.HasProperties || row.Encryption is { } encryption && !ReferenceEquals(encryption, row.Peek())))
                _row.Add((Path(at), row));
            Find(row, at);
        }
    }

    // The steps to a value by its keys, each a position or a name
    private Hop Path(System.Collections.Generic.IReadOnlyList<global::app.type.item.@this> keys)
    {
        var types = _context.App.type.list;
        Hop? next = null;
        for (var at = keys.Count - 1; at >= 0; at--)
        {
            var name = keys[at].ToString()!;
            // a name that begins with ! would read what is about the value
            next = keys[at] is global::app.type.item.text.@this && !name.StartsWith('!')
                ? new Property("." + name, name, next, types[typeof(Property)])
                : new Index($"[{name}]", keys[at], next, types[typeof(Index)]);
        }
        return next!;
    }

    /// <summary>Its rows, <paramref name="about"/> writing what is about each value.</summary>
    internal async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer,
        System.Func<Data, System.Threading.Tasks.ValueTask> about)
    {
        writer.BeginArray(_row.Count);
        foreach (var (path, data) in _row)
        {
            writer.BeginObject();
            writer.Name("path");
            writer.BeginArray(path.Chain.Count());
            foreach (var hop in path.Chain) await hop.Output(writer);
            writer.EndArray();
            await about(data);
            writer.EndObject();
        }
        writer.EndArray();
    }

    /// <summary>Puts what the record says back on <paramref name="data"/> and on each value inside it, opening only what lies
    /// on its path; why, when one leads nowhere. It is no change to the value, so who signed it stays.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Put(Data data)
    {
        if (_properties != null) data.Properties = _properties;
        var signatures = data.Signature;
        foreach (var (path, about) in _row)
        {
            var at = data;
            foreach (var hop in path.Chain)
            {
                at = await hop.Slot(at, _context);
                if (!at.Success) return at.Error;
                if (!at.IsInitialized) return new global::app.error.@this(
                    $"what is kept about '{string.Concat(path.Chain.Select(step => step.Text))}' leads nowhere in the value", "InsideNotFound", 400);
            }
            var row = at.Copy();
            row.Attachment.Properties = about.Properties;
            row.Encryption = about.Encryption;
            var written = await path.Write(data, row, _context, asked: Hop.Asked.Nothing);
            if (!written.Success) return written.Error;
        }
        if (signatures != null) data.Signature = signatures;
        return null;
    }

    private (Hop, Data) Row(ref global::app.type.item.kind.json.Reader reader)
    {
        var keys = new System.Collections.Generic.List<global::app.type.item.@this>();
        var about = new Data("", context: _context);
        reader.BeginObject();
        while (reader.NextName(out var field))
        {
            if (field == "path")
            {
                reader.BeginArray();
                while (reader.NextElement())
                {
                    keys.Add(Key(ref reader));
                    if (keys.Count > Deepest) throw Malformed();
                }
                reader.EndArray();
            }
            else if (field == "properties") about.Properties = Properties.Read(ref reader);
            // only plang's own store says it
            else if (field == Encryption.Schema && reader.View.Keeps)
                about.Encryption = global::app.data.schema.@this.Instance.Reader(Encryption.Schema).Read(ref reader).Encryption;
            else throw Malformed();
        }
        reader.EndObject();
        return keys.Count == 0 ? throw Malformed() : (Path(keys), about);
    }

    // One step's key: {"property":"lines"}, {"index":{"number":0}} or {"index":{"text":"k"}}, and no other
    private global::app.type.item.@this Key(ref global::app.type.item.kind.json.Reader reader)
    {
        global::app.type.item.@this key;
        reader.BeginObject();
        if (!reader.NextName(out var kind)) throw Malformed();
        if (kind == "property") key = Text(ref reader);
        else
        {
            if (kind != "index") throw Malformed();
            reader.BeginObject();
            if (!reader.NextName(out var type)) throw Malformed();
            key = type switch
            {
                "number" => global::app.type.item.number.@this.Create(reader.Number())!,
                "text" => Text(ref reader),
                _ => throw Malformed(),
            };
            if (reader.NextName(out _)) throw Malformed();
            reader.EndObject();
        }
        if (reader.NextName(out _)) throw Malformed();
        reader.EndObject();
        return key;
    }

    private global::app.type.item.text.@this Text(ref global::app.type.item.kind.json.Reader reader)
        => new(reader.String(), _context.App.type.list[typeof(global::app.type.item.text.@this)]);

    private global::app.error.DeclinedException Malformed() => new(new global::app.error.@this(
        "what is kept about something inside a value isn't written as plang writes it: a path of members and positions, and what is about the value there",
        "InsideInvalid", 400));
}
