namespace app.type.schema.list;

/// <summary>
/// The app's schemas: the type each schema file is, read by the first step that asks for it and kept while the file is as
/// it was. An app and every sub app under it have one, so a file is read once for all of them.
/// </summary>
internal sealed class @this
{
    private readonly global::app.type.list.@this _types;

    // The type each file was read into, and the file as it was before the read.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<item.path.@this,
        (global::app.type.@this Type, item.path.@this.StatInfo Stat)> _read = new();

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
        var type = await new serializer.Reader(path, _types, context).Read(root);
        // two first asks at once both read it, and both answer the one that is kept
        return _read.AddOrUpdate(path, (type, now), (_, kept) => kept.Stat.Same(now) ? kept : (type, now)).Type;
    }

    // Where a file that is somewhere in the app was found, by its name.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, item.path.@this> _found =
        new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether <paramref name="type"/> is one <paramref name="word"/> names, written after <c>is</c>: a file's
    /// name is any type from a file of that name, a file (<c>orders/line.schema.json</c>) the type from that one. Null when
    /// no file answers to the word, so it names nothing. A file is looked for only when the type isn't one, and only for a
    /// word <paramref name="isStep"/>, the step itself, wrote: any other could come from outside, and names what the value
    /// is or a file that was read.</summary>
    internal async System.Threading.Tasks.Task<bool?> Is(global::app.type.@this type, string word, bool isStep,
        global::app.actor.context.@this context)
    {
        if (schema.@this.IsFile(word))
        {
            var path = item.path.@this.Resolve(word, context);
            if (type.Schema?.Is(path) == true) return true;
            return _read.ContainsKey(path) || isStep && await Exists(path, context) ? false : null;
        }
        if (type.Schema?.Is(word) == true) return true;
        // a word that is no file's name would be read as a pattern or a folder
        if (word.IndexOfAny(['*', '?', '/', '\\']) >= 0) return null;
        var file = word + schema.@this.Extension;
        if (_read.Keys.Any(read => string.Equals(read.Name.ToString(), file, System.StringComparison.OrdinalIgnoreCase))) return false;
        if (!isStep) return null;
        if (await Exists(item.path.@this.Resolve(file, context), context)) return false;
        // looked at again, not searched for again
        if (_found.TryGetValue(file, out var known) && await Exists(known, context)) return false;
        var found = await context.App.filesystem.root.List(file, true, context);
        // an app whose folder isn't on disk has no file
        if (found.Error is { Status.IsNotFound: true }) return null;
        if (!found.Success) throw new global::app.error.AppException(found.Error!);
        if (await found.Value() is not { CountRaw: > 0 } files || files.At(0, context)?.Peek() is not item.path.@this first) return null;
        _found[file] = first;
        return false;
    }

    private async System.Threading.Tasks.Task<bool> Exists(item.path.@this path, global::app.actor.context.@this context)
    {
        var stat = await path.Stat(context);
        if (!stat.Success) throw new global::app.error.AppException(stat.Error!);
        return await stat.Value() is { Exists: true };
    }

    private global::app.error.DeclinedException Refused(string why) => new(new global::app.error.@this(why, "SchemaInvalid", 400));
}
