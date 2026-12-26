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
        var path = item.path.@this.Resolve(name, context);
        while (true)
        {
            var reader = new serializer.Reader(this, _types, context);
            var file = await reader.Read(path)
                ?? throw new global::app.error.AppException(new global::app.error.@this($"there is no schema {name}: {path.Raw} was not found", "NotFound", 404));
            // two first asks at once both read it, and the later reads again, from what the first kept: a file is one type
            if (Keep(reader.Opened)) return file.Says[""].Type!;
        }
    }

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
        if (await content.Value() is not item.dict.@this root) throw Refused($"{path.Raw} is no schema plang can use: it isn't a json object");
        var file = new file.@this(path, now);
        return (file, new Opened(file, root, kept));
    }

    // Where a file that is somewhere in the app was found, by its name.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, item.path.@this> _found =
        new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether <paramref name="word"/> names a schema's file: one by its path (<c>orders/line.schema.json</c>), or
    /// any of that name in the app (<c>line</c>), or a type that a file which was read has under <c>$defs</c>. One is
    /// looked for on the disk only for a word <paramref name="isStep"/>, the step itself, wrote: any other could come from
    /// outside, and names only a file that was read.</summary>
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
        if (await found.Value() is not { CountRaw: > 0 } files || files.At(0, context)?.Peek() is not item.path.@this first) return false;
        _found[file] = first;
        return true;
    }

    private async System.Threading.Tasks.Task<bool> Exists(item.path.@this path, global::app.actor.context.@this context)
    {
        var stat = await path.Stat(context);
        if (!stat.Success) throw new global::app.error.AppException(stat.Error!);
        return await stat.Value() is { Exists: true };
    }

    private global::app.error.DeclinedException Refused(string why) => new(new global::app.error.@this(why, "SchemaInvalid", 400));
}
