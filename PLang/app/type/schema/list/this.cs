namespace app.type.schema.list;

/// <summary>
/// The app's schemas: the type each schema file is, read by the first step that asks for it and kept while the file is as
/// it was. An app and every sub app under it have one, so a file is read once for all of them.
/// </summary>
internal sealed class @this
{
    private readonly global::app.type.list.@this _types;
    private readonly field.@this _field;

    // The type each file was read into, and the file as it was before the read.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<item.path.@this,
        (global::app.type.@this Type, item.path.@this.StatInfo Stat)> _read = new();

    /// <summary>The schemas of the app <paramref name="types"/> are the types of.</summary>
    internal @this(global::app.type.list.@this types)
    {
        _types = types;
        _field = new(types, this);
    }

    /// <summary>Whether <paramref name="name"/> is written as a schema's file is, not as a type's name. One that ends in
    /// <c>.json</c> alone is too: <see cref="Load"/> says how to name it.</summary>
    internal bool IsFile(string? name) => name?.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Whether <paramref name="name"/> is a type of plang's a field may have.</summary>
    internal bool Takes(string name) => _field.Takes(name);

    /// <summary>Whether <paramref name="written"/>, a type as it was written, has a schema: it names a file or says a
    /// dict's fields, at any depth.</summary>
    internal bool Has(item.@this? written, global::app.actor.context.@this context)
        => HasFile(written, context) || written is item.dict.@this type && (type.Has("schema") || Has(type.Get("kind", context)?.Peek(), context));

    // Whether a type as it was written names a schema's file, at any depth.
    private bool HasFile(item.@this? written, global::app.actor.context.@this context) => written switch
    {
        item.text.@this text => IsFile(text.ToString()),
        item.dict.@this type => HasFile(type.Get("name", context)?.Peek(), context) || HasFile(type.Get("kind", context)?.Peek(), context)
            || type.Get("schema", context)?.Peek() is item.dict.@this fields && fields.Entries(context).Any(field => HasFile(field.Peek(), context)),
        _ => false,
    };

    /// <summary>The type <paramref name="written"/> says, each file it names read; why it is none, else. Only a type the
    /// step itself wrote names a file: its value is of the type <c>type</c>, as the type's reader answers it. One a
    /// variable holds could come from outside, and its sender would pick which file is read.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this<global::app.type.@this>> Type(item.@this written,
        global::app.actor.context.@this context)
    {
        if (written.Type.Name != "type" && HasFile(written, context))
            return context.Error<global::app.type.@this>(new global::app.error.@this(
                "a schema's file is named by the step itself, never by a variable", "SchemaInvalid", 400));
        try { return context.Ok(await _field.Read(written, "", context)); }
        catch (global::app.error.AppException refused) { return context.Error<global::app.type.@this>(refused.Error); }
    }

    /// <summary>The type the file <paramref name="name"/> says, found from the running goal's folder: the one read before
    /// while the file is as it was, else read now. One that can't be read, or is no schema, declines.</summary>
    internal async System.Threading.Tasks.Task<global::app.type.@this> Load(string name, global::app.actor.context.@this context)
    {
        if (!name.EndsWith(schema.@this.Extension, System.StringComparison.OrdinalIgnoreCase))
            throw Refused($"'{name}' is no schema's file: its name ends in {schema.@this.Extension} ({name[..^".json".Length]}{schema.@this.Extension})");
        var path = item.path.@this.Resolve(name, context);
        var named = path.Name.ToString()[..^schema.@this.Extension.Length];
        if (_types.Contains(named)) throw Refused($"{name} has the name of plang's own type {named}: give the file another name");

        // the file as it is before the read: a change during it is read again on the next use
        var stat = await path.Stat(context);
        if (!stat.Success) throw new global::app.error.AppException(stat.Error!);
        if (await stat.Value() is not { Exists: true } now)
            throw new global::app.error.AppException(new global::app.error.@this($"there is no schema {name}: {path.Raw} was not found", "NotFound", 404));
        if (_read.TryGetValue(path, out var read) && read.Stat.Same(now)) return read.Type;

        var file = await path.Read(context);
        if (!file.Success) throw new global::app.error.AppException(file.Error!);
        if (await file.Value() is not item.dict.@this root) throw Refused($"{path.Raw} is no schema plang can use: it isn't a json object");
        var type = await new serializer.Reader(path, _field, _types, context).Read(root);
        // two first asks at once both read it, and both answer the one that is kept
        return _read.AddOrUpdate(path, (type, now), (_, kept) => kept.Stat.Same(now) ? kept : (type, now)).Type;
    }

    private global::app.error.DeclinedException Refused(string why) => new(new global::app.error.@this(why, "SchemaInvalid", 400));
}
