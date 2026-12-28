namespace app.type.reader;

/// <summary>
/// The fallback reader for a type that ships no reader of its own: the item owns how it's made,
/// so the stored value is read as its generic record — an object into a plang <c>dict</c>, an array into a
/// <c>list</c>, a scalar into its plang scalar — and the type makes itself from that record
/// (<c>type.Make</c> → the item's own <c>ICreate.Create</c>). A type that can't be made from a record declines,
/// and the decline is the read's answer, thrown to the read boundary (a settings class whose stored row is of an
/// older shape surfaces <c>SettingsUnreadable</c> this way).
/// </summary>
internal sealed class Record : global::app.type.reader.ITypeReader
{
    private readonly string _type;
    public Record(string type) => _type = type;

    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this(_type, kind), context]);
        global::app.type.item.@this record = reader.Peek() switch
        {
            global::app.type.format.TokenKind.Object => new global::app.type.item.dict.serializer.Reader().Read(ref reader, null),
            global::app.type.format.TokenKind.Array => new global::app.type.item.list.serializer.Reader().Read(ref reader, null),
            global::app.type.format.TokenKind.String => global::app.type.item.@this.Create(reader.String(), context),
            global::app.type.format.TokenKind.Number => global::app.type.item.@this.Create(reader.Number(), context),
            global::app.type.format.TokenKind.Bool => global::app.type.item.@this.Create(reader.Bool(), context),
            _ => global::app.type.item.@this.Create(null, context),
        };
        var data = new global::app.data.@this("", context: context);
        // The type carries its kind to the item's Create, but keeps _type's OWN class — never resolving the kind
        // to a subclass. A {setting, kind:<path>} older-shape row (the path riding as the kind) thus reaches
        // setting.Create as the base setting WITH that kind, so it declines loudly instead of reading as a
        // bare node: a row with its kind dropped would look like a node and read as nothing — silent.
        // A name the app holds no type for (its module went, another plang wrote it) declines too: the value is
        // unreadable, and only a read of it says so.
        if (!context.App.type.list.Contains(_type))
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                $"Unknown type '{_type}'", "UnknownType", 400));
        var owner = context.App.type.list[_type];
        // a family whose kind names no member the app holds (a choice of a set that is gone) has no class to make one by
        if (owner.ClrType is { ContainsGenericParameters: true })
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                string.IsNullOrEmpty(kind) ? $"A '{_type}' names no kind to read it by" : $"Unknown type '{_type}' of kind '{kind}'",
                "UnknownType", 400));
        var type = string.IsNullOrEmpty(kind) ? owner : new global::app.type.@this(_type, owner.ClrType, kind);
        // Construct, not Make: a settings class is an ICreate<setting> subtype whose own Make declines — its
        // base's Create makes it by its declared.ClrType.
        global::app.type.item.@this? value;
        try { value = type.Construct(record, data); }
        // the class has no way to be made from a record (.NET's own throw, which carries no Error)
        catch (System.Exception ex) when (ex is System.MissingMethodException or System.InvalidCastException)
        {
            throw new global::app.error.DeclinedException(Nothing(type, record, ex));
        }
        if (value is not null) return value;
        // A type that CAN'T be made from its record declines with the reason its own Create gave — a
        // DeclinedException, which source.Value catches and answers softly on the binding (Success=false, the
        // error named), never thrown to the courier. One that gave none is named all the same: who reads the value is
        // told, never handed an empty one. Only a bare setting is a node that holds no record, and reads as absent.
        if (data.Error == null && owner.ClrType == typeof(global::app.type.item.setting.@this))
            return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this(_type, kind), context]);
        throw new global::app.error.DeclinedException(data.Error ?? Nothing(type, record));
    }

    // why a value is not empty but unreadable: its type makes nothing of what it holds
    private global::app.error.@this Nothing(global::app.type.@this type, global::app.type.item.@this record, System.Exception? exception = null)
        => new($"a '{type}' can't be made from a {record.Type.Name}", "CreateItemDeclined", 400) { Exception = exception };
}
