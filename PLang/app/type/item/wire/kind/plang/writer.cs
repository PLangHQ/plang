using System.Text.Json;

namespace app.type.item.wire.kind.plang;

/// <summary>
/// plang's own writer — <c>application/plang</c>: json, where every Data shows what it is. A record is
/// <c>{"@schema": "data"?, "name"?, "type", "value", "variable"?, "properties"?}</c>: <c>@schema</c> at a layer, the
/// name and the stored variables in the Store view only (a server's binding label is not API surface), the properties in
/// what plang keeps for itself (its store, a run at rest), the type as plang's kind shows it (its identity). Everything else is json's, written by the json writer it holds.
/// </summary>
public sealed class Writer : global::app.type.format.IWriter
{
    private readonly global::app.type.item.kind.json.Writer _json;

    /// <summary>plang's writer over <paramref name="writer"/>, for <paramref name="view"/>, asked by
    /// <paramref name="context"/>; its kind wire's <c>plang</c> among the asker's types.</summary>
    public Writer(Utf8JsonWriter writer, global::app.View view, global::app.actor.context.@this context)
    {
        _json = new global::app.type.item.kind.json.Writer(writer, view, context);
        View = view;
        Context = context;
        Kind = context.App.type.list.Plang;
    }

    /// <summary>A writer whose bytes are hashed to tell a value (the step cache's fingerprint): the record it begins with is
    /// written without its name, who signed it and what its value came encrypted with, in every view — the first is what a
    /// variable calls the value, the last how this app keeps it. A record nested inside it keeps its own.</summary>
    internal bool Hashed { private get; init; }

    // the record it began with: the one hashed
    private global::app.data.@this? _first;

    public global::app.type.kind.@this Kind { get; }
    public global::app.View View { get; }
    public global::app.actor.context.@this Context { get; }

    // The records being written whose value refers to content (a file, a url), the innermost last, each with the Data it is
    // written as: the value the content opens to. Made by the first; most writes have none.
    private System.Collections.Generic.Stack<(global::app.data.@this Record, global::app.data.@this Opened)>? _content;

    /// <summary>A value written in plang's format: its plang look (characters that already are json pasted), else its
    /// own write. What refers to content is the value its record opened to.</summary>
    public System.Threading.Tasks.ValueTask Write(global::app.type.item.@this value)
        => _signature is { } signature && ReferenceEquals((global::app.type.item.@this?)_first!.Error ?? _first.Peek(), value) ? signature.Top.Signed(this)
            : _content != null && _content.TryPeek(out var content) && ReferenceEquals(content.Record.Peek(), value)
                ? content.Opened.Peek().Output(this) : value.Write(this);

    // Who signed the value of the record it began with, where plang keeps it: that value is written as the layer they signed,
    // and the record is the app's own around it
    private global::app.type.item.signature.list.@this? _signature;

    // What a record holding `reference` is written as: the value it opens to, with its own type and what came with it, since
    // who reads it back may have no such file, or another one of that name. It is opened as the Data itself would be, in its
    // own context: plang's own store writes as the app, which holds none of the variables a program's template names. The
    // Data is a program's, so it is left as it is. Content that can't be read stops the write.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Open(global::app.data.@this record,
        global::app.type.item.content.@this reference)
    {
        var read = new global::app.data.@this(record.Name, reference, context: record.Context);
        var value = await read.Value();
        if (!read.Success) throw new global::app.error.AppException(read.Error!);
        return new global::app.data.@this(record.Name, value, context: Context)
        {
            Attachment = (read.Carried ?? record.Carried)?.Copy(),
            Encryption = read.Encryption ?? record.Encryption
        };
    }

    public async System.Threading.Tasks.ValueTask BeginRecord(global::app.data.@this record, bool layer)
    {
        _first ??= record;
        var hashed = Hashed && ReferenceEquals(record, _first);
        if (layer && !Hashed && View.Keeps && !ReferenceEquals(View, global::app.View.Snapshot) && ReferenceEquals(record, _first)
            && record.Signature is { Top.Record: not null } signature) _signature = signature;
        var isSigned = _signature != null && ReferenceEquals(record, _first);
        // a dump and a run at rest keep what refers to the content, and never read it
        if (!isSigned && record.Error == null && record.Peek() is global::app.type.item.content.@this reference
            && !ReferenceEquals(View, global::app.View.Debug) && !ReferenceEquals(View, global::app.View.Snapshot))
        {
            var opened = await Open(record, reference);
            (_content ??= new()).Push((record, opened));
            record = opened;
        }
        _json.BeginObject();
        // the layer marker (data, beside signature/encryption/compression) — only where a layer begins
        if (layer)
        {
            _json.Name(global::app.data.@this.WireSchema);
            _json.String(global::app.data.@this.WireSchemaData);
        }
        // the name the record shows under, as the view says — never the hashed record's
        if (!hashed && View.Name(record) is { } name)
        {
            _json.Name("name");
            _json.String(name);
        }
        // a layer somebody signed says the type itself
        if (!isSigned && (record.Error?.Type ?? record.Type) is { IsNull: false } type)
        {
            _json.Name("type");
            await type.Output(this);
        }
        _json.Name("value");
    }

    public async System.Threading.Tasks.ValueTask EndRecord(global::app.data.@this record)
    {
        if (_signature != null && ReferenceEquals(record, _first))
        {
            // a run's own bytes say what is about it, and about what is in it
            if (record.Type?.View == null)
            {
                await About(record);
                var inside = new global::app.data.inside.@this(record, Context);
                if (!inside.IsEmpty)
                {
                    _json.Name(global::app.data.inside.@this.Name);
                    await inside.Write(this, About);
                }
            }
            _json.EndObject();
            return;
        }
        var hashed = Hashed && ReferenceEquals(record, _first);
        if (_content != null && _content.TryPeek(out var content) && ReferenceEquals(content.Record, record)) record = _content.Pop().Opened;
        // a value kept as written names its variables beside it, as the view keeps them
        await View.Variables(record.Peek(), this);
        await Properties(record);
        // the properties a program added to the value, beside it, the list writing itself; none added, nothing said
        if (record.HasProperty)
        {
            _json.Name("property");
            await record.Property.Output(this);
        }
        if (!hashed) await Encryption(record);
        _json.EndObject();
    }

    // What the app says about a value somebody signed
    private async System.Threading.Tasks.ValueTask About(global::app.data.@this data)
    {
        await Properties(data);
        await Encryption(data);
    }

    // what is about the value, in what plang keeps for itself
    private async System.Threading.Tasks.ValueTask Properties(global::app.data.@this record)
    {
        if (View.Properties(record) is not { } properties) return;
        _json.Name("properties");
        _json.BeginObject();
        foreach (var kvp in properties)
        {
            _json.Name(kvp.Key);
            // a final leaf whose token says its type is that token; any other value is written as its own layer (its
            // schema first, its type named), so it reads back as itself — one read off the wire unopened among them:
            // its form is its type's, so it is written as it came
            var value = global::app.type.item.@this.Create(kvp.Value, Context);
            try
            {
                if (value.IsLeaf && value.IsFinal && value.Type.IsToken) await value.Output(this);
                else await new global::app.data.@this("", value, context: Context).Output(this, layer: true);
            }
            catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under($"!{kvp.Key}"); }
        }
        _json.EndObject();
    }

    // what the value came encrypted with, in what plang keeps (a run at rest, a row of its store): read back, the value is
    // encrypted again when it is saved. One still closed is that very value, and is written as the value alone. A file others
    // may be given never says it
    private async System.Threading.Tasks.ValueTask Encryption(global::app.data.@this record)
    {
        if (!View.Keeps || ReferenceEquals(View.Shown, global::app.View.Out) || record.Encryption is not { } encryption || ReferenceEquals(encryption, record.Peek())) return;
        _json.Name(global::app.module.crypto.type.encryption.@this.Schema);
        await encryption.Output(this);
    }

    public void Null() => _json.Null();
    public void Bool(bool value) => _json.Bool(value);
    public void Int(int value) => _json.Int(value);
    public void Long(long value) => _json.Long(value);
    public void Float(float value) => _json.Float(value);
    public void Double(double value) => _json.Double(value);
    public void String(string value) => _json.String(value);
    public void Raw(string value) => _json.Raw(value);
    public void Raw(byte[] value) => _json.Raw(value);
    public void DateTime(System.DateTime value) => _json.DateTime(value);
    public void DateTimeOffset(System.DateTimeOffset value) => _json.DateTimeOffset(value);
    public void TimeSpan(System.TimeSpan value) => _json.TimeSpan(value);
    public void Guid(System.Guid value) => _json.Guid(value);
    public void Enum(System.Enum value) => _json.Enum(value);
    public void Decimal(decimal value) => _json.Decimal(value);
    public void Bytes(byte[] value, global::app.type.kind.@this kind) => _json.Bytes(value, kind);
    public void BeginArray(int count) => _json.BeginArray(count);
    public void EndArray() => _json.EndArray();
    public void BeginObject() => _json.BeginObject();
    public void Name(string name) => _json.Name(name);
    public void EndObject() => _json.EndObject();
}
