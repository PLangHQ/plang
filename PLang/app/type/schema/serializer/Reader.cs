namespace app.type.schema.serializer;

/// <summary>
/// Reads a json schema file, and every file it names, into the types they say. Every word is taken, or refused by its name
/// and where it stands: a word passed over would be a rule nobody checks. Nothing else of what a file holds is told.
/// </summary>
internal sealed class Reader(list.@this schemas, global::app.type.list.@this types, global::app.actor.context.@this context)
{
    // Whose each word is that is about values of one type. A constant, the same for every app.
    private static readonly System.Collections.Frozen.FrozenDictionary<string, string> _about =
        System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(new System.Collections.Generic.Dictionary<string, string>
        {
            ["minLength"] = "text", ["maxLength"] = "text", ["pattern"] = "text", ["format"] = "text",
            ["minimum"] = "number", ["maximum"] = "number", ["exclusiveMinimum"] = "number", ["exclusiveMaximum"] = "number",
            ["multipleOf"] = "number",
            ["items"] = "list", ["minItems"] = "list", ["maxItems"] = "list", ["uniqueItems"] = "list",
            ["properties"] = "dict", ["required"] = "dict", ["additionalProperties"] = "dict", ["minProperties"] = "dict",
            ["maxProperties"] = "dict",
        });

    /// <summary>The files this read opened, for the list to keep.</summary>
    internal System.Collections.Generic.IReadOnlyList<file.@this> File => _opened;

    private readonly System.Collections.Generic.List<file.@this> _opened = [];

    // Every file this read has met, kept ones too: one is opened once, and two may name each other.
    private readonly System.Collections.Generic.Dictionary<item.path.@this, file.@this> _met = [];

    // Where in a file the read stands: the field, as a program writes its path.
    private readonly record struct Place(file.@this File, string Field)
    {
        internal Place Of(string name) => this with { Field = Field.Length == 0 ? name : $"{Field}.{name}" };
        internal Place Row => this with { Field = $"{Field}[]" };
    }

    // What one schema says a value is: its type, whether a null is taken too (null when it doesn't say), its default.
    private readonly record struct Said(global::app.type.@this Type, bool? Nullable, global::app.data.@this? Default = null);

    // A type may have itself in it, so its fields are read once it is made: what is left to read.
    private readonly System.Collections.Generic.Queue<System.Func<System.Threading.Tasks.Task>> _unread = new();

    // The schemas this read made, and of each what it builds on, until those fields are put beside its own.
    private readonly System.Collections.Generic.List<schema.@this> _made = [];
    private readonly System.Collections.Generic.Dictionary<schema.@this, (global::app.type.@this[] Part, Place Place)> _apart = [];

    // The type made for a value that is two at once.
    private readonly System.Collections.Generic.Dictionary<(global::app.type.@this, global::app.type.@this), global::app.type.@this> _both = [];

    // The names each `required` says, and the fields that must have them: a part's are its whole's.
    private readonly System.Collections.Generic.List<(System.Collections.Generic.List<string> Name, property.list.@this Of, Place Place)> _required = [];

    // The default written for a field, until it is made.
    private readonly System.Collections.Generic.Dictionary<property.@this, (global::app.data.@this Value, Place Place)> _default = [];

    /// <summary>The file <paramref name="path"/> is, its types read, with every file it names; null when there is
    /// none.</summary>
    internal async System.Threading.Tasks.Task<file.@this?> Read(item.path.@this path)
    {
        var file = await Open(path);
        while (_unread.TryDequeue(out var read)) await read();
        // putting two fields together may make a type of both, put together in its turn
        for (var i = 0; i < _made.Count; i++) Join(_made[i]);
        foreach (var (names, field, place) in _required)
            if (names.Find(name => field[name] is null) is { } unknown)
                throw Refused($"`required` names '{unknown}', which `properties` doesn't have", place);
        var asked = new System.Collections.Generic.HashSet<schema.@this>();
        foreach (var made in _made) await Default(made, asked);
        return file;
    }

    // The file `path` is, met before or opened now, its types still to be read; null when there is none.
    private async System.Threading.Tasks.Task<file.@this?> Open(item.path.@this path)
    {
        if (_met.TryGetValue(path, out var met)) return met;
        if (await schemas.File(path, context) is not { } file) return null;
        _met[path] = file;
        if (file.Says.Count > 0) return file;
        _opened.Add(file);
        // all of it is read, also what nothing names: a word plang doesn't take is refused wherever it stands
        _unread.Enqueue(async () =>
        {
            await Named(file, "");
            if (await Defs(file) is not { } defs) return;
            foreach (var name in defs.KeyNames.ToList()) await Named(file, name);
        });
        return file;
    }

    // The schemas the file has by name; null when it has none.
    private async System.Threading.Tasks.Task<item.dict.@this?> Defs(file.@this file)
        => file.Root.Get("$defs", context) is not { } defs ? null
            : await defs.Value() as item.dict.@this ?? throw Refused("`$defs` is an object, each schema's name and the schema", new(file, ""));

    // The type `file` has by `name`, the whole file's for none; null when it has none of that name. One that is asked for
    // while it is being made, by a `$ref` at `asker`, can't be: it would be a list of itself, or build on itself.
    private async System.Threading.Tasks.Task<Said?> Named(file.@this file, string name, Place asker = default)
    {
        if (file.Says.TryGetValue(name, out var says))
            return says.Type is { } type ? new Said(type, says.Nullable)
                : throw Refused($"`$ref` names {(name.Length == 0 ? file.Path.Raw : $"#/$defs/{name}")}, which is itself made of this", asker);
        item.@this written = file.Root;
        if (name.Length > 0)
        {
            if ((await Defs(file))?.Get(name, context) is not { } def) return null;
            written = await def.Value();
        }
        file.Says[name] = default;
        var place = new Place(file, name.Length == 0 ? "" : $"$defs.{name}");
        // plang's own code asks a type by its word (`image`, `goal`), so a file's never goes by one
        var whole = file.Path.Name.ToString();
        var word = name.Length > 0 ? name : whole[..^schema.@this.Extension.Length];
        var said = await Schema(written, place, isNamed: true, path: name.Length == 0 ? file.Path : null,
            name: !types.Contains(word) ? word : name.Length == 0 ? whole : null);
        if (said.Default != null) throw Refused("`default` is for a field", place);
        file.Says[name] = (said.Type, said.Nullable);
        return said;
    }

    // The type a `$ref` names, in this file or another.
    private async System.Threading.Tasks.Task<Said> Ref(item.@this written, Place place)
    {
        const string defs = "#/$defs/";
        var name = written is item.text.@this ? written.ToString()! : "";
        if (name.StartsWith(defs, System.StringComparison.Ordinal) && name.Length > defs.Length)
            return await Named(place.File, name[defs.Length..], place) ?? throw Refused($"`$ref` names {name}, which the file doesn't have", place);
        if (!name.EndsWith(schema.@this.Extension, System.StringComparison.OrdinalIgnoreCase)
            || name.Contains("://") || name.StartsWith("//") || name.IndexOfAny(['*', '?', '\\', '#']) >= 0)
            throw Refused($"`$ref` is a file whose name ends in {schema.@this.Extension}, found from this file's folder, or {defs} and a "
                + "name this file has there. A web address is never asked", place);
        var path = item.path.@this.Resolve(name.StartsWith('/') ? name : $"{place.File.Path.Parent.Raw.TrimEnd('/')}/{name}", context);
        var file = await Open(path) ?? throw Refused($"`$ref` names {name}, and there is no {path.Raw}", place);
        place.File.Names.Add(file);
        return (await Named(file, "", place))!.Value;
    }

    // What the schema `written` says. Its fields are read later, into the type it answers. One in an `allOf` is a part of
    // `whole`, whose fields its `required` may name.
    private async System.Threading.Tasks.Task<Said> Schema(item.@this written, Place place, property.list.@this? whole = null,
        bool isNamed = false, item.path.@this? path = null, string? name = null)
    {
        if (written is not item.dict.@this dict) throw Refused("a schema is an object", place);

        global::app.type.@this? type = null;
        bool? nullable = null;
        global::app.data.@this? @default = null;
        Said? named = null;
        item.list.@this? all = null;
        // the words about values of one type, and the ones about any value
        var about = new System.Collections.Generic.Dictionary<string, item.@this>();
        var any = new System.Collections.Generic.Dictionary<string, item.@this>();
        foreach (var word in dict.Entries(context))
        {
            var value = await word.Value();
            switch (word.Name)
            {
                case "type": (type, nullable) = Type(value, place); break;
                case "default": @default = word; break;
                case "enum" or "const": any[word.Name] = value; break;
                case "$ref": named = await Ref(value, place); break;
                case "$defs" when ReferenceEquals(dict, place.File.Root): break;
                case "$defs": throw Refused("`$defs` stands at the top of the file", place);
                case "allOf":
                    all = value is item.list.@this { CountRaw: > 0 } list ? list : throw Refused("`allOf` is a list of schemas", place);
                    break;
                case "$schema" or "$id" or "$comment" or "title" or "description" or "examples" or "deprecated"
                    or "readOnly" or "writeOnly": break;
                default:
                    if (!_about.ContainsKey(word.Name)) throw Refused($"`{word.Name}` is no word plang takes", place);
                    about[word.Name] = value;
                    break;
            }
        }

        // a file, or a name in it, that is only another is still a type by its own name
        if (named is { } only && !isNamed && all == null && type == null && about.Count == 0 && any.Count == 0)
            return only with { Default = @default };

        var property = new property.list.@this();
        var part = new System.Collections.Generic.List<Said>();
        if (named is { } first) part.Add(first);
        if (all != null)
            foreach (var row in all.Items(context)) part.Add(await Schema(await row.Value(), place, whole ?? property));

        // with no `type`, the words say it; none of them, any value
        var isSaid = type != null;
        type ??= types[about.Count == 0 ? "item" : _about[about.Keys.First()]];
        if (about.Keys.FirstOrDefault(word => _about[word] != type.Name) is { } other)
            throw Refused(isSaid ? $"`{other}` is no word of a {type.Name}"
                : $"it has the words of a {type.Name} and of a {_about[other]}: `{other}`", place);

        var rule = new System.Collections.Generic.List<global::app.type.rule.@this>();
        foreach (var (word, value) in about)
        {
            if (Rule(word, value, place) is { } one) rule.Add(one);
            if (word == "required") _required.Add((Names(value, place), whole ?? property, place));
        }
        // the values it may be are made as what is sent is: one with a `format` is compared as its text
        var sent = part.Select(said => said.Type).Prepend(type).FirstOrDefault(said => !said.Polymorphic) ?? type;
        sent = IsText(sent) ? types["text"] : sent.Name != "number" ? types[sent.Name]
            : sent.kind.IsEmpty ? types["number"] : types["number"].Kinded(sent.kind.Name);
        foreach (var (word, value) in any)
        {
            var allowed = await Allowed(word, value, sent, place);
            // a null is taken when it is one of them
            nullable = allowed.Any(one => one.IsNull) && nullable != false;
            rule.Add(word == "const" ? new item.rule.@const(allowed[0]) : new item.rule.@enum(allowed));
        }

        // what each thing in it is, or what its text says
        (item.@this Schema, Place Place)? each = about.TryGetValue("items", out var items) ? (items, place.Row)
            : about.TryGetValue("additionalProperties", out var others) && others is item.dict.@this or item.@bool.@this { Value: true }
                ? (others, place.Of("*")) : null;
        if (each is { } inside)
        {
            // `true` is any value, as a schema that says nothing is
            var read = inside.Schema is item.@bool.@this && type.Name == "dict" ? new Said(types["item"], null)
                : await Schema(inside.Schema, inside.Place);
            // a field holds that it may be null; a row has no field, so its type does
            var element = read.Nullable != true ? read.Type
                : Together(types["item"], new(), [new item.rule.@null()], [read.Type], inside.Place, read.Type.Schema?.Path, read.Type.Schema?.Name);
            type = Of(type, element, inside.Place);
        }
        else if (about.TryGetValue("format", out var format)) type = Format(format, place);

        foreach (var said in part)
        {
            // each that says so must take a null
            nullable = nullable == null ? said.Nullable : nullable & (said.Nullable ?? true);
            @default ??= said.Default;
        }
        if (!isNamed && part.Count == 0 && rule.Count == 0 && !about.ContainsKey("properties")) return new(type, nullable, @default);

        if (about.TryGetValue("properties", out var properties))
        {
            if (properties is not item.dict.@this fields) throw Refused("`properties` is an object, each field's name and its schema", place);
            _unread.Enqueue(() => Fields(fields, property, place));
        }
        return new(Together(type, property, rule, [.. part.Select(said => said.Type)], place, path, name), nullable, @default);
    }

    // Reads each field `written` says into `property`.
    private async System.Threading.Tasks.Task Fields(item.dict.@this written, property.list.@this property, Place place)
    {
        foreach (var entry in written.Entries(context))
        {
            var said = await Schema(await entry.Value(), place.Of(entry.Name));
            var field = new property.@this { Name = entry.Name, Type = said.Type, Nullable = said.Nullable == true };
            if (said.Default != null) _default[field] = (said.Default, place.Of(entry.Name));
            property.Add(field);
        }
    }

    // The type that is `type`, with its own fields and rules, and every `part` too. The parts' rules are its own at once,
    // and their fields once all are read (Join).
    private global::app.type.@this Together(global::app.type.@this type, property.list.@this property,
        System.Collections.Generic.List<global::app.type.rule.@this> rule, global::app.type.@this[] part, Place place,
        item.path.@this? path = null, string? name = null)
    {
        var whole = new global::app.type.@this(type.Family, type.kind.IsEmpty ? null : type.kind, false, null) { Schema = new(property, [.. rule]) };
        foreach (var other in part) whole = Narrower(whole, other, place);
        // a null is taken where all of them take one, which is said here and not by a part
        var kept = part.SelectMany(other => other.Schema?.Rule ?? []).Where(one => one is not item.rule.@null);
        var made = new schema.@this(property, [.. rule.Concat(kept).Distinct()], path, name,
            [.. part.Select(other => other.Schema).OfType<schema.@this>()]);
        _made.Add(made);
        _apart[made] = (part, place);
        return new(whole.Family, whole.kind.IsEmpty ? null : whole.kind, false, null) { Schema = made };
    }

    // A type for a value that is both `one` and `other`.
    private global::app.type.@this Both(global::app.type.@this one, global::app.type.@this other, Place place)
    {
        if (Has(one, other)) return one;
        if (Has(other, one)) return other;
        // asked again by a field that leads back here
        if (!_both.TryGetValue((one, other), out var both))
            _both[(one, other)] = both = Together(types["item"], new(), IsNull(one) && IsNull(other) ? [new item.rule.@null()] : [],
                [one, other], place);
        return both;

        // whether the first says all the second does, what each is of too: a list of numbers is no list of whole ones
        bool Has(global::app.type.@this all, global::app.type.@this some)
            => ReferenceEquals(all, some) || IsNull(all) == IsNull(some) && all.Is(some)
                && (Element(some) is not { } its || Element(all) is { } each && Has(each, its));

        bool IsNull(global::app.type.@this type) => type.Schema?.Rule.Any(rule => rule is item.rule.@null) == true;
    }

    // Of two types a value has at once, the one that says more, and what each is of put together.
    private global::app.type.@this Narrower(global::app.type.@this one, global::app.type.@this other, Place place)
    {
        if (one.Polymorphic) return other;
        if (other.Polymorphic) return one;
        // what is sent as a text may be another type by its format
        if (IsText(one) && IsText(other))
        {
            if (one.Name == "text" && one.kind.IsEmpty) return other;
            if (other.Name == "text" && other.kind.IsEmpty) return one;
        }
        if (one.Name != other.Name) throw Refused($"no value is both {one.Face} and {other.Face}", place);
        if (Element(one) is { } each) return Element(other) is { } its ? Of(one, Both(each, its, place.Row), place.Row) : one;
        if (one.kind.IsEmpty) return other;
        return other.kind.IsEmpty || one.kind.Name == other.kind.Name ? one
            : throw Refused($"no value is both {one.Face} and {other.Face}", place);
    }

    // Whether what is sent for it is a text, which its `format` may make another type.
    private bool IsText(global::app.type.@this type)
        => type.Name == "text" || type.Schema?.Rule.Any(rule => rule.Word == "format") == true;

    // What a list or a dict of one type is of; null for any other type.
    private global::app.type.@this? Element(global::app.type.@this type)
        => (type.kind as item.list.kind.element.@this)?.Element ?? (type.kind as item.dict.kind.element.@this)?.Element;

    // The list, or the dict, that is of `element`.
    private global::app.type.@this Of(global::app.type.@this type, global::app.type.@this element, Place place)
        => new(type.Family, type.Family.kind.Coin(element) ?? throw Refused($"a {type.Name} can't be of '{element.Face}'", place), false, null);

    // Puts the fields of what `schema` builds on beside its own: one that both have is both, its default the nearest.
    private void Join(schema.@this schema)
    {
        if (!_apart.Remove(schema, out var apart)) return;
        foreach (var part in apart.Part)
        {
            if (part.Schema == null) continue;
            Join(part.Schema);
            foreach (var field in part.Schema.Property)
            {
                if (schema.Property[field.Name] is not { } nearest) { schema.Property.Add(field); continue; }
                var both = new property.@this
                {
                    Name = nearest.Name, Type = Both(nearest.Type, field.Type, apart.Place.Of(field.Name)),
                    Nullable = nearest.Nullable && field.Nullable,
                    Default = nearest.Default ?? (_default.ContainsKey(nearest) ? null : field.Default),
                };
                if (nearest.Default == null && (_default.TryGetValue(nearest, out var written) || _default.TryGetValue(field, out written)))
                    _default[both] = written;
                schema.Property.Set(both);
            }
        }
    }

    // Makes the defaults of the fields `schema` has. Those inside a field come first: a default that is a dict is filled
    // from them.
    private async System.Threading.Tasks.Task Default(schema.@this schema, System.Collections.Generic.HashSet<schema.@this> asked)
    {
        if (!asked.Add(schema)) return;
        foreach (var field in schema.Property.ToList())
        {
            for (var type = field.Type; type != null; type = Element(type))
                if (type.Schema != null) await Default(type.Schema, asked);
            if (!_default.TryGetValue(field, out var written)) continue;
            schema.Property.Set(new property.@this
            {
                Name = field.Name, Type = field.Type, Nullable = field.Nullable, Default = await Made(field, written.Value, written.Place),
            });
        }
    }

    // The type `written` names, and whether null is taken too: a word, or a word and "null".
    private (global::app.type.@this Type, bool Nullable) Type(item.@this written, Place place)
    {
        var words = (written is item.list.@this list ? list.Items(context).Select(row => row.Peek()) : [written])
            .Select(word => word is item.text.@this ? word.ToString()! : $"a {word.Type.Name}").ToList();
        var nullable = words.Remove("null");
        return (words is [var word] ? word : null) switch
        {
            "string" => (types["text"], nullable),
            "number" => (types["number"], nullable),
            "integer" => (types["number"].Kinded("long"), nullable),
            "boolean" => (types["bool"], nullable),
            "object" => (types["dict"], nullable),
            "array" => (types["list"], nullable),
            _ => throw Refused($"`type` is one of string, number, integer, boolean, object, array, and \"null\" beside it, not '{string.Join(", ", words)}'", place),
        };
    }

    // The type a text's `format` says. A closed list: a type that names something for the app to open is none of it.
    private global::app.type.@this Format(item.@this written, Place place)
    {
        var word = written is item.text.@this ? written.ToString()! : $"a {written.Type.Name}";
        return word switch
        {
            "date-time" => types["datetime"],
            "date" or "time" or "duration" or "sensitive" => types[word],
            "uuid" => types["guid"],
            "email" or "uri" => types["text"],
            // by its mime (`text/markdown`), or as plang writes a type and its kind (`text/md`)
            _ when word.Split('/') is [("text" or "image") and var family, var name]
                && (types.Format(word) ?? types[family].kind[name]) is { } kind && kind.Owner?.Name == family => types.Of(kind, context),
            _ => throw Refused("`format` is one of date-time, date, time, duration, uuid, email, uri, sensitive, or what a text or an image "
                + $"holds, like image/gif, not '{word}'", place),
        };
    }

    // The rule `word` writes; null for a word that is no rule.
    private global::app.type.rule.@this? Rule(string word, item.@this value, Place place)
    {
        switch (word)
        {
            case "minLength": return new item.text.rule.minLength(Count(word, value, place));
            case "maxLength": return new item.text.rule.maxLength(Count(word, value, place));
            case "pattern":
                if (value is not item.text.@this) throw Refused("`pattern` is a regular expression", place);
                try { return new item.text.rule.pattern(value.ToString()!); }
                catch (System.Exception ex) when (ex is System.ArgumentException or System.NotSupportedException)
                {
                    throw Refused("`pattern` is no regular expression plang can run: it takes no lookahead, lookbehind or backreference", place);
                }
            case "format":
                return value.ToString() switch
                {
                    "email" => new item.text.rule.email(),
                    "uri" => new item.text.rule.uri(),
                    _ when Format(value, place).Name == "image" => new item.image.rule.format(),
                    _ => new item.text.rule.format(),
                };
            case "minimum": return new item.number.rule.minimum(Number(word, value, place));
            case "maximum": return new item.number.rule.maximum(Number(word, value, place));
            case "exclusiveMinimum": return new item.number.rule.exclusiveMinimum(Number(word, value, place));
            case "exclusiveMaximum": return new item.number.rule.exclusiveMaximum(Number(word, value, place));
            case "multipleOf":
                var step = Number(word, value, place);
                return step > 0 ? new item.number.rule.multipleOf(step) : throw Refused("`multipleOf` is more than 0", place);
            case "minItems": return new item.list.rule.minItems(Count(word, value, place));
            case "maxItems": return new item.list.rule.maxItems(Count(word, value, place));
            case "uniqueItems": return Truth(word, value, place) ? new item.list.rule.uniqueItems() : null;
            case "minProperties": return new item.dict.rule.minProperties(Count(word, value, place));
            case "maxProperties": return new item.dict.rule.maxProperties(Count(word, value, place));
            case "required": return new item.dict.rule.@required(Names(value, place));
            // a schema says what each of them is, which is the dict's kind
            case "additionalProperties": return value is item.dict.@this || Truth(word, value, place) ? null : new item.dict.rule.additionalProperties();
            default: return null;
        }
    }

    private System.Collections.Generic.List<string> Names(item.@this written, Place place)
        => written is item.list.@this list ? list.Items(context).Select(row => row.Peek().ToString()!).ToList()
            : throw Refused("`required` is a list of the fields' names", place);

    private int Count(string word, item.@this value, Place place)
    {
        var count = Number(word, value, place);
        return count >= 0 && count.IsKind("int") ? (int)count : throw Refused($"`{word}` is a whole number, 0 or more", place);
    }

    private item.number.@this Number(string word, item.@this value, Place place)
        => value as item.number.@this ?? throw Refused($"`{word}` is a number", place);

    private bool Truth(string word, item.@this value, Place place)
        => (value as item.@bool.@this ?? throw Refused($"`{word}` is true or false", place)).Value;

    // The values `word` allows, each made a `type`.
    private async System.Threading.Tasks.Task<System.Collections.Generic.List<item.@this>> Allowed(string word, item.@this written,
        global::app.type.@this type, Place place)
    {
        System.Collections.Generic.IEnumerable<global::app.data.@this> values =
            word == "const" ? [new global::app.data.@this("", written, context: context)]
            : written is item.list.@this { CountRaw: > 0 } list ? list.Items(context)
            : throw Refused("`enum` is a list of the values it may be", place);
        var allowed = new System.Collections.Generic.List<item.@this>();
        foreach (var value in values)
        {
            if (value.Peek().IsNull) { allowed.Add(value.Peek()); continue; }
            allowed.Add(await new make.@this(context).Start(type, value)
                ?? throw Refused($"`{word}` has a value that is no {type.Name}", place));
        }
        return allowed;
    }

    // What `field` is when it wasn't sent, made by the field's own type and asked its rules.
    private async System.Threading.Tasks.Task<item.@this> Made(property.@this field, global::app.data.@this written, Place place)
    {
        if (written.Peek().IsNull && field.Nullable) return new item.@null.@this(field.Type);
        var make = new make.@this(context);
        var made = await make.Start(field.Type, written);
        return made != null && make.Problem.Count == 0 ? made
            : throw Refused($"`default` doesn't fit its own field: {make.Problem}", place);
    }

    private global::app.error.DeclinedException Refused(string why, Place place)
        => new(new global::app.error.@this(
            $"{place.File.Path.Raw} is no schema plang can use{(place.Field.Length == 0 ? "" : $", at `{place.Field}`")}: {why}", "SchemaInvalid", 400));
}
