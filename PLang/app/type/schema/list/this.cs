namespace app.type.schema.list;

/// <summary>
/// The app's schemas: the type each schema file is, read by the first step that asks for it and kept while the file is as
/// it was. An app and every sub app under it have one, so a file is read once for all of them.
/// </summary>
internal sealed class @this
{
    private readonly global::app.type.list.@this _types;

    // Each file that was read, by where it is.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<item.path.@this, file.@this> _read = new();

    /// <summary>The schemas of the app <paramref name="types"/> are the types of.</summary>
    internal @this(global::app.type.list.@this types) => _types = types;

    /// <summary>The type <paramref name="written"/> says, each file it names read; why it is none, else.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this<global::app.type.@this>> Type(item.@this written,
        global::app.actor.context.@this context)
    {
        try
        {
            // its name and its kind as their variables fill them: with no schema in it then, it is a type like any other
            if (written is item.dict.@this dict && !dict.Has("schema"))
            {
                var filled = new System.Collections.Generic.Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
                foreach (var word in dict.Entries(context))
                {
                    filled[word.Name] = await word.Value();
                    if (!word.Success) return context.Error<global::app.type.@this>(word.Error!);
                }
                written = new item.dict.@this(filled, dict.Type);
                if (!schema.@this.Has(written, context))
                {
                    var data = context.Ok(written);
                    return global::app.type.@this.Create(written, null, data) is { } plain ? context.Ok(plain)
                        : context.Error<global::app.type.@this>(data.Error!);
                }
            }
            return context.Ok(await new field.@this(written, _types, this, context).Start());
        }
        catch (global::app.error.AppException refused) { return context.Error<global::app.type.@this>(refused.Error); }
    }

    /// <summary>The type the file <paramref name="name"/> says, found from the running goal's folder: the one read before
    /// while the file is as it was, else read now. One that can't be read, or is no schema, declines.</summary>
    internal async System.Threading.Tasks.Task<global::app.type.@this> Load(string name, global::app.actor.context.@this context)
    {
        if (!name.EndsWith(schema.@this.Extension, System.StringComparison.OrdinalIgnoreCase))
            throw Refused($"'{name}' is no schema's file: its name ends in {schema.@this.Extension} ({name[..^".json".Length]}{schema.@this.Extension})");
        return (await Read(item.path.@this.Resolve(name, context), name, context)).Says[""].Type!;
    }

    // The file `path` is, which goes by `name`, as it is now.
    private async System.Threading.Tasks.Task<file.@this> Read(item.path.@this path, string name, global::app.actor.context.@this context)
    {
        while (true)
        {
            var reader = new serializer.Reader(this, _types, context);
            var file = await reader.Read(path)
                ?? throw new global::app.error.AppException(new global::app.error.@this($"there is no schema {name}: {path.Raw} was not found", "NotFound", 404));
            // two first asks at once both read it, and the later reads again, from what the first kept: a file is one type
            if (Keep(reader.Opened)) return file;
        }
    }

    /// <summary>The schema of a type that was kept: it stands at <paramref name="address"/>, and goes by the one at
    /// <paramref name="by"/> when that is another. No file is opened.</summary>
    internal schema.@this Address(string address, string? by, global::app.actor.context.@this context)
    {
        var place = Place(address, context);
        file.place.@this? named = by == null ? null : Place(by, context);
        return new address.@this(place, named, (named ?? place).Name(_types));
    }

    // The place that `file.place.Address` wrote, in a file that is only named.
    private schema.file.place.@this Place(string address, global::app.actor.context.@this context)
    {
        var at = address.LastIndexOf('#');
        var isDivided = at > 0 && address[..at].EndsWith(schema.@this.Extension, System.StringComparison.OrdinalIgnoreCase);
        var path = isDivided ? address[..at] : address;
        if (!path.EndsWith(schema.@this.Extension, System.StringComparison.OrdinalIgnoreCase)) throw Refused("a kept type names what is no schema's file");
        return new(new file.@this(item.path.@this.Resolve(path, context)),
            isDivided ? address[(at + 1)..].Replace("%23", "#").Replace("%25", "%") : "");
    }

    /// <summary>The type the file of <paramref name="place"/> says there. A kept value names it, and anyone may have written
    /// what was kept, so nothing is asked for it: a file the app may read is read as it is now, and any other is the one
    /// the program has read, the disk not looked at. One it hasn't read, or a place the file doesn't have, is the
    /// error.</summary>
    internal async System.Threading.Tasks.Task<global::app.type.@this> At(file.place.@this place, global::app.actor.context.@this context)
    {
        var path = place.File.Path;
        file.@this? file;
        if (path.Location(context.Filesystem)?.Standing(item.path.verb.read, context.Filesystem) == true) file = await Read(path, path.Raw, context);
        else if (!_read.TryGetValue(path, out file))
            throw new global::app.error.AppException(new global::app.error.@this(
                $"the schema {path.Raw} hasn't been read since the app started, and a kept value doesn't have it read: "
                    + $"a step has to use it first (set %x% = %y% as {path.Raw})", "SchemaUnread", 403));
        return file.At(place.Pointer)
            ?? throw new global::app.error.AppException(new global::app.error.@this($"the schema {path.Raw} has no {place.Pointer} any more", "NotFound", 404));
    }

    /// <summary><paramref name="type"/> with each address in it opened: its own, a field's, and that of what a list or a dict
    /// is of. Itself when it has none.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.type.@this> Open(global::app.type.@this type, global::app.actor.context.@this context)
    {
        var schema = type.Schema;
        if (schema is { IsAddress: true }) return await schema.Open(context);
        // what a file says is opened; one written where it is used may name files
        if (schema is { Place: null })
        {
            property.list.@this? fields = null;
            foreach (var field in schema.Property)
            {
                var its = await Open(field.Type, context);
                if (ReferenceEquals(its, field.Type)) continue;
                if (fields == null)
                {
                    fields = new();
                    foreach (var one in schema.Property) fields.Add(one);
                }
                fields.Set(new property.@this { Name = field.Name, Type = its, Nullable = field.Nullable, Default = field.Default });
            }
            if (fields != null) schema = new written.@this(fields, schema.Rule);
        }
        var element = type.Element;
        var row = element == null ? null : await Open(element, context);
        return ReferenceEquals(row, element) && ReferenceEquals(schema, type.Schema) ? type
            : new(type.Family, row != null ? type.Family.kind.Coin(row) : type.kind.IsEmpty ? null : type.kind, type.Strict, type.Template)
                { Schema = schema };
    }

    /// <summary>What each row of a list, or each value of a dict, of <paramref name="type"/> is, when that says what is in one
    /// and <paramref name="view"/> keeps it: the whole says it then, and not each row. Null when each says its own.</summary>
    internal global::app.type.@this? Row(global::app.type.@this type, global::app.View view)
        => type.Element is { IsShaped: true } row && view.Shows(schema.@this.Member, tagged: true) ? row : null;

    /// <summary>What each row of a list, or each value of a dict, of <paramref name="type"/> surely is. Null when that isn't
    /// known: a part of its schema may say more of one, its file isn't read, or it is a dict with a schema, whose fields
    /// differ.</summary>
    internal global::app.type.@this? Each(global::app.type.@this type)
    {
        if (type.Schema is not { } schema) return type.Element;
        if (schema.IsAddress || type.kind is not item.list.kind.element.@this) return null;
        return schema.Parts().Exists(part => part.Element != null) ? null : type.Element;
    }

    /// <summary>Whether a value of <paramref name="type"/> is a secret, or may have one in it. One whose address isn't opened
    /// may.</summary>
    internal bool IsSecret(global::app.type.@this type) => IsSecret(type, []);

    // A type may have itself in it: each schema is asked once.
    private bool IsSecret(global::app.type.@this type, System.Collections.Generic.HashSet<schema.@this> asked)
        => type.Name == "sensitive" || type.Element is { } element && IsSecret(element, asked)
            || type.Schema is { } schema && asked.Add(schema)
                && (schema.IsAddress || schema.Property.Any(field => IsSecret(field.Type, asked)) || schema.Every().Any(part => IsSecret(part, asked)));

    /// <summary>A <paramref name="File"/> opened, and while its types are read: the <paramref name="Root"/> written in it,
    /// and the one that was kept <paramref name="Before"/> it, if any.</summary>
    internal readonly record struct Opened(file.@this File, item.dict.@this Root, file.@this? Before);

    // Keeps the files one read opened, together, since their types are made of each other's; false when another read has
    // kept one of them since.
    private bool Keep(System.Collections.Generic.IReadOnlyCollection<Opened> opened)
    {
        if (opened.Count == 0) return true;
        lock (_read)
        {
            foreach (var one in opened)
                if (!ReferenceEquals(_read.GetValueOrDefault(one.File.Path), one.Before)) return false;
            foreach (var one in opened) _read[one.File.Path] = one.File;
            return true;
        }
    }

    /// <summary>The file <paramref name="path"/> is: the one kept, whose types are read, while it and what it names are as
    /// they were, with nothing opened; else opened now, none of its types read yet. Null when there is none.</summary>
    internal async System.Threading.Tasks.Task<(file.@this File, Opened? Opened)?> File(item.path.@this path, global::app.actor.context.@this context)
    {
        if (_read.TryGetValue(path, out var kept) && await kept.IsCurrent(context)) return (kept, null);

        // the file as it is before the read: a change during it is read again on the next use
        var stat = await path.Stat(context);
        if (!stat.Success) throw new global::app.error.AppException(stat.Error!);
        if (await stat.Value() is not { Exists: true } now) return null;
        var content = await path.Read(context);
        if (!content.Success) throw new global::app.error.AppException(content.Error!);
        var reference = content.Peek() as item.content.@this;
        if (await content.Value() is not item.dict.@this root) throw Refused($"{path.Raw} is no schema plang can use: it isn't a json object");
        // the bytes its types are read from, of the same read
        var file = new file.@this(path, now, reference?.Bytes);
        return (file, new Opened(file, root, kept));
    }

    // Where a file that is somewhere in the app was found, by its name.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, item.path.@this> _found =
        new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether <paramref name="word"/> names a schema's file: one by its path (<c>orders/line.schema.json</c>), or
    /// any of that name in the app (<c>line</c>), or a type that a file which was read has under <c>$defs</c>. One is
    /// looked for on the disk only for a word <paramref name="isStep"/>, the step itself, wrote: any other could come from
    /// outside, and names only a file that was read. One that isn't found, where folders of the app weren't looked in, can't
    /// be told: the error names them.</summary>
    internal async System.Threading.Tasks.Task<bool> Has(string word, bool isStep, global::app.actor.context.@this context)
    {
        if (schema.@this.IsFile(word))
            return item.path.@this.Resolve(word, context) is var path && (_read.ContainsKey(path) || isStep && await Exists(path, context));
        // a word that is no file's name would be read as a pattern or a folder
        if (word.IndexOfAny(['*', '?', '/', '\\']) >= 0) return false;
        var file = word + schema.@this.Extension;
        foreach (var (path, read) in _read)
            if (string.Equals(path.Name.ToString(), file, System.StringComparison.OrdinalIgnoreCase) || read.Has(word)) return true;
        if (!isStep) return false;
        if (await Exists(item.path.@this.Resolve(file, context), context)) return true;
        // looked at again, not searched for again
        if (_found.TryGetValue(file, out var known) && await Exists(known, context)) return true;
        var found = await context.App.filesystem.root.List(file, true, context);
        // an app whose folder isn't on disk has no file
        if (found.Error is { Status.IsNotFound: true }) return false;
        if (!found.Success) throw new global::app.error.AppException(found.Error!);
        if (await found.Value() is { CountRaw: > 0 } files && files.At(0, context)?.Peek() is item.path.@this first)
        {
            _found[file] = first;
            return true;
        }
        if (found.Properties["skipped"] is not item.list.@this<item.path.@this> { CountRaw: > 0 } skipped) return false;
        throw new global::app.error.AppException(new global::app.error.ServiceError(
            $"Unknown type '{word}': no {file} was found, and these folders were not looked in, each one that can't be read, isn't allowed, or is a link that leads back to a folder it is in: "
                + string.Join(", ", skipped.Items()), "UnknownType", 400));
    }

    private async System.Threading.Tasks.Task<bool> Exists(item.path.@this path, global::app.actor.context.@this context)
    {
        var stat = await path.Stat(context);
        if (!stat.Success) throw new global::app.error.AppException(stat.Error!);
        return await stat.Value() is { Exists: true };
    }

    private global::app.error.DeclinedException Refused(string why) => new(new global::app.error.@this(why, "SchemaInvalid", 400));
}
