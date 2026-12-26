namespace app.type.schema.serializer;

/// <summary>
/// Reads one json schema file into the type it says. Every word is taken, or refused by its name and where it stands: a
/// word passed over would be a rule nobody checks. Nothing else of what the file holds is told.
/// </summary>
internal sealed class Reader(item.path.@this path, global::app.type.list.@this types, global::app.actor.context.@this context)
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

    /// <summary>The type the file's content, <paramref name="root"/>, says.</summary>
    internal async System.Threading.Tasks.Task<global::app.type.@this> Read(item.dict.@this root)
    {
        var read = await Property(root, "", "");
        if (read.Default != null) throw Refused("`default` is for a field", "");
        // plang's own code asks a type by its word (`image`, `goal`), so a file's never goes by one
        var file = path.Name.ToString();
        var word = file[..^global::app.type.schema.@this.Extension.Length];
        // what the whole is, holding the file
        return new global::app.type.@this(read.Type.Family, read.Type.kind.IsEmpty ? null : read.Type.kind, false, null)
        {
            Schema = new(read.Type.Schema?.Property ?? new(), read.Type.Schema?.Rule ?? [], path, types.Contains(word) ? file : word)
                { IsOpen = read.Type.Schema?.IsOpen == true },
        };
    }

    // One schema in the file, as the property `name` it says: its type, whether it may be null, its default.
    private async System.Threading.Tasks.Task<property.@this> Property(item.@this written, string name, string place)
    {
        if (written is not item.dict.@this schema) throw Refused("a schema is an object", place);

        global::app.type.@this? type = null;
        var nullable = false;
        global::app.data.@this? @default = null;
        // the words about values of one type, and the ones about any value
        var about = new System.Collections.Generic.Dictionary<string, item.@this>();
        var any = new System.Collections.Generic.Dictionary<string, item.@this>();
        foreach (var word in schema.Entries(context))
        {
            var value = await word.Value();
            switch (word.Name)
            {
                case "type": (type, nullable) = Type(value, place); break;
                case "default": @default = word; break;
                case "enum" or "const": any[word.Name] = value; break;
                case "$schema" or "$id" or "$comment" or "title" or "description" or "examples" or "deprecated"
                    or "readOnly" or "writeOnly": break;
                default:
                    if (!_about.ContainsKey(word.Name)) throw Refused($"`{word.Name}` is no word plang takes", place);
                    about[word.Name] = value;
                    break;
            }
        }

        // with no `type`, the words say it; none of them, any value
        var isSaid = type != null;
        type ??= types[about.Count == 0 ? "item" : _about[about.Keys.First()]];
        if (about.Keys.FirstOrDefault(word => _about[word] != type.Name) is { } other)
            throw Refused(isSaid ? $"`{other}` is no word of a {type.Name}"
                : $"it has the words of a {type.Name} and of a {_about[other]}: `{other}`", place);

        var property = new property.list.@this();
        if (about.TryGetValue("properties", out var properties))
        {
            if (properties is not item.dict.@this named) throw Refused("`properties` is an object, each field's name and its schema", place);
            foreach (var field in named.Entries(context))
                property.Add(await Property(await field.Value(), field.Name, place.Length == 0 ? field.Name : $"{place}.{field.Name}"));
        }
        var rule = new System.Collections.Generic.List<global::app.type.rule.@this>();
        foreach (var (word, value) in about)
            if (Rule(word, value, property, place) is { } one) rule.Add(one);
        foreach (var (word, value) in any)
        {
            var allowed = await Allowed(word, value, type, place);
            // a null is taken when it is one of them
            nullable = allowed.Any(one => one.IsNull) && (nullable || !isSaid);
            rule.Add(word == "const" ? new item.rule.@const(allowed[0]) : new item.rule.@enum(allowed));
        }

        // what each thing in it is, or what its text says
        (item.@this Schema, string Place)? each = about.TryGetValue("items", out var items) ? (items, $"{place}[]")
            : about.TryGetValue("additionalProperties", out var additional) && additional is item.dict.@this
                ? (additional, place.Length == 0 ? "*" : $"{place}.*") : null;
        // `true`, or a schema that says nothing, keeps the other fields as they came
        var isOpen = about.TryGetValue("additionalProperties", out var others) && others is item.@bool.@this { Value: true };
        if (each is { } inside)
        {
            var read = await Property(inside.Schema, "", inside.Place);
            var element = read.Type;
            // a field holds that it may be null; a row has no field, so its type does
            if (read.Nullable)
                element = new global::app.type.@this(element.Family, element.kind.IsEmpty ? null : element.kind, false, null)
                {
                    Schema = new(element.Schema?.Property ?? new(), [.. element.Schema?.Rule ?? [], new item.rule.@null()])
                        { IsOpen = element.Schema?.IsOpen == true },
                };
            isOpen = type.Name == "dict" && element is { Polymorphic: true, Schema: null };
            if (!isOpen)
                type = new global::app.type.@this(type, type.kind.Coin(element)
                    ?? throw Refused($"a {type.Name} can't be of '{element.Face}'", inside.Place), false, null);
        }
        else if (about.TryGetValue("format", out var format)) type = Format(format, place);

        if (rule.Count > 0 || about.ContainsKey("properties"))
            type = new global::app.type.@this(type.Family, type.kind.IsEmpty ? null : type.kind, false, null) { Schema = new(property, [.. rule]) { IsOpen = isOpen } };
        return new property.@this
        {
            Name = name, Type = type, Nullable = nullable, Default = await Default(@default, type, nullable, place),
        };
    }

    // The type `written` names, and whether null is taken too: a word, or a word and "null".
    private (global::app.type.@this Type, bool Nullable) Type(item.@this written, string place)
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
    private global::app.type.@this Format(item.@this written, string place)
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

    // The rule `word` writes, `property` being the fields its dict has; null for a word that is no rule.
    private global::app.type.rule.@this? Rule(string word, item.@this value, property.list.@this property, string place)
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
            case "required":
                if (value is not item.list.@this list) throw Refused("`required` is a list of the fields' names", place);
                var names = list.Items(context).Select(row => row.Peek().ToString()!).ToList();
                if (names.Find(name => property[name] is null) is { } unknown)
                    throw Refused($"`required` names '{unknown}', which `properties` doesn't have", place);
                return new item.dict.rule.@required(names);
            case "additionalProperties":
                // a schema says what each of them is, which is the dict's kind
                if (value is item.dict.@this || Truth(word, value, place)) return null;
                return new item.dict.rule.additionalProperties(
                    property.Select(field => field.Name).ToHashSet(System.StringComparer.OrdinalIgnoreCase));
            default: return null;
        }
    }

    private int Count(string word, item.@this value, string place)
    {
        var count = Number(word, value, place);
        return count >= 0 && count.IsKind("int") ? (int)count : throw Refused($"`{word}` is a whole number, 0 or more", place);
    }

    private item.number.@this Number(string word, item.@this value, string place)
        => value as item.number.@this ?? throw Refused($"`{word}` is a number", place);

    private bool Truth(string word, item.@this value, string place)
        => (value as item.@bool.@this ?? throw Refused($"`{word}` is true or false", place)).Value;

    // The values `word` allows, each made the type `type` the file says; one with a `format` is compared as its text.
    private async System.Threading.Tasks.Task<System.Collections.Generic.List<item.@this>> Allowed(string word, item.@this written,
        global::app.type.@this type, string place)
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

    // What the field is when it wasn't sent, made by the field's own type and asked its rules; null when the file says none.
    private async System.Threading.Tasks.Task<item.@this?> Default(global::app.data.@this? written, global::app.type.@this type,
        bool nullable, string place)
    {
        if (written == null) return null;
        if (written.Peek().IsNull && nullable) return new item.@null.@this(type);
        var make = new make.@this(context);
        var made = await make.Start(type, written);
        return made != null && make.Problem.Count == 0 ? made
            : throw Refused($"`default` doesn't fit its own field: {make.Problem}", place);
    }

    private global::app.error.DeclinedException Refused(string why, string place)
        => new(new global::app.error.@this(
            $"{path.Raw} is no schema plang can use{(place.Length == 0 ? "" : $", at `{place}`")}: {why}", "SchemaInvalid", 400));
}
