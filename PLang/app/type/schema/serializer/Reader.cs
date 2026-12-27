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
            ["maxProperties"] = "dict", ["dependentRequired"] = "dict",
        });

    /// <summary>The files this read opened, for the list to keep.</summary>
    internal System.Collections.Generic.IReadOnlyCollection<list.@this.Opened> Opened => _opened.Values;

    private readonly System.Collections.Generic.Dictionary<file.@this, list.@this.Opened> _opened = [];

    // Every file this read has met, kept ones too: one is opened once, and two may name each other.
    private readonly System.Collections.Generic.Dictionary<item.path.@this, file.@this> _met = [];

    // What one schema says a value is: its type, whether a null is taken too (null when it doesn't say), its default, and
    // how many schemas deep it is, itself one.
    private readonly record struct Said(global::app.type.@this Type, bool? Nullable, item.@this? Default = null, int Deep = 0);

    // A type may have itself in it, so its fields are read once it is made: what is left to read.
    private readonly System.Collections.Generic.Queue<System.Func<System.Threading.Tasks.Task>> _unread = new();

    // The schemas this read makes, and what is several of them at once.
    private readonly whole.@this _whole = new(types, context);

    // The names each `required` and `dependentRequired` says, and the fields that must have them.
    private readonly System.Collections.Generic.List<(string Word, System.Collections.Generic.List<string> Name, property.list.@this Of, file.place.@this Place)> _required = [];

    // The fields of each schema that a value is only asked about, and the word that asks (`if`, `not`).
    private readonly System.Collections.Generic.Dictionary<property.list.@this, string> _asked = [];

    /// <summary>The file <paramref name="path"/> is, its types read, with every file it names; null when there is
    /// none.</summary>
    internal async System.Threading.Tasks.Task<file.@this?> Read(item.path.@this path)
    {
        var file = await Open(path);
        while (_unread.TryDequeue(out var read)) await read();
        await _whole.End();
        foreach (var (word, names, field, place) in _required)
            if (names.Find(name => field[name] is null) is { } unknown)
                throw place.Refused($"`{word}` names '{unknown}', which `properties` doesn't have"
                    + (_asked.TryGetValue(field, out var asks) ? $": to ask whether it was sent, write \"{unknown}\": {{}} in the `{asks}`'s own `properties`" : ""));
        return file;
    }

    // The file `path` is, met before or opened now, its types still to be read; null when there is none.
    private async System.Threading.Tasks.Task<file.@this?> Open(item.path.@this path)
    {
        if (_met.TryGetValue(path, out var met)) return met;
        if (await schemas.File(path, context) is not var (file, opened)) return null;
        _met[path] = file;
        if (opened is not { } one) return file;
        _opened[file] = one;
        // all of it is read, also what nothing names: a word plang doesn't take is refused wherever it stands
        _unread.Enqueue(async () =>
        {
            await Named(file, "");
            if (await Defs(file) is not { } defs) return;
            foreach (var name in defs.KeyNames.ToList()) await Named(file, name);
        });
        return file;
    }

    // The schemas the file has by name; null when it has none, or was read before: it says all of them then.
    private async System.Threading.Tasks.Task<item.dict.@this?> Defs(file.@this file)
        => !_opened.TryGetValue(file, out var opened) || opened.Root.Get("$defs", context) is not { } defs ? null
            : await defs.Value() as item.dict.@this
              ?? throw new file.place.@this(file, "").Refused("`$defs` is an object, each schema's name and the schema");

    // The type `file` has by `name`, the whole file's for none; null when it has none of that name. One that is asked for
    // while it is being made, by a `$ref` at `asker`, can't be: it would be a list of itself, or build on itself.
    private async System.Threading.Tasks.Task<Said?> Named(file.@this file, string name, file.place.@this asker = default)
    {
        if (file.Says.TryGetValue(name, out var says))
        {
            if (says.Type is not { } type)
                throw asker.Refused($"`$ref` names {(name.Length == 0 ? file.Path.Raw : $"#/$defs/{name}")}, which is itself made of this");
            Reach(says.Deep, asker);
            return new Said(type, says.Nullable);
        }
        item.@this written;
        if (name.Length == 0) written = _opened[file].Root;
        else if ((await Defs(file))?.Get(name, context) is { } def) written = await def.Value();
        else return null;
        file.Set(name, null);
        var place = new file.place.@this(file, "");
        if (name.Length > 0) place = place.Named(name);
        var said = await Schema(written, place, isNamed: true);
        if (said.Default != null) throw place.Refused("`default` is for a field");
        file.Set(name, said.Type, said.Nullable, said.Deep);
        return said;
    }

    // The type a `$ref` names, in this file or another.
    private async System.Threading.Tasks.Task<Said> Ref(item.@this written, file.place.@this place)
    {
        const string defs = "#/$defs/";
        var name = written is item.text.@this ? written.ToString()! : "";
        if (name.StartsWith(defs, System.StringComparison.Ordinal) && name.Length > defs.Length)
            return await Named(place.File, name[defs.Length..], place) ?? throw place.Refused($"`$ref` names {name}, which the file doesn't have");
        if (!name.EndsWith(schema.@this.Extension, System.StringComparison.OrdinalIgnoreCase)
            || name.Contains("://") || name.StartsWith("//") || name.IndexOfAny(['*', '?', '\\', '#']) >= 0)
            throw place.Refused($"`$ref` is a file whose name ends in {schema.@this.Extension}, found from this file's folder, or {defs} and a "
                + "name this file has there. A web address is never asked");
        var path = item.path.@this.Resolve(name.StartsWith('/') ? name : $"{place.File.Path.Parent.Raw.TrimEnd('/')}/{name}", context);
        var file = await Open(path) ?? throw place.Refused($"`$ref` names {name}, and there is no {path.Raw}");
        place.File.Add(file);
        return (await Named(file, "", place))!.Value;
    }

    // How many schemas the read stands in, whichever file each is in. A field's is read later, so it stands in none.
    private int _deep;

    // What the schema `written` says. Its fields are read later, into the type it answers. One in an `allOf` is part of
    // another, whose fields, `of`, its `required` may name.
    private async System.Threading.Tasks.Task<Said> Schema(item.@this written, file.place.@this place, property.list.@this? of = null,
        bool isNamed = false)
    {
        // one that is only another's name is that one, and stands no deeper than it does
        if (!isNamed && written is item.dict.@this { CountRaw: 1 } only && only.KeyNames.First() == "$ref")
            return await Written(written, place, of, isNamed);
        var beside = _deepest;
        Reach(1, place);
        _deepest = ++_deep;
        var said = await Written(written, place, of, isNamed);
        said = said with { Deep = _deepest - --_deep };
        _deepest = System.Math.Max(beside, _deepest);
        return said;
    }

    // The deepest that what stands in the schema being read has come.
    private int _deepest;

    // What is asked for at `place` is `deep` schemas deep. Whatever walks a type calls itself for each, so past the deepest
    // the file is refused, in whichever order its schemas are written.
    private void Reach(int deep, file.place.@this place)
    {
        if (_deep + deep > schema.field.@this.Deepest) throw place.Refused($"a schema is nested deeper than {schema.field.@this.Deepest}");
        _deepest = System.Math.Max(_deepest, _deep + deep);
    }

    private async System.Threading.Tasks.Task<Said> Written(item.@this written, file.place.@this place, property.list.@this? of, bool isNamed)
    {
        if (written is not item.dict.@this dict) throw place.Refused("a schema is an object");

        global::app.type.@this? type = null;
        bool? nullable = null;
        item.@this? @default = null;
        Said? named = null;
        item.list.@this? all = null;
        // the words about values of one type, and the ones about any value
        var about = new System.Collections.Generic.Dictionary<string, item.@this>();
        var any = new System.Collections.Generic.Dictionary<string, item.@this>();
        // and the ones that have other schemas apply to it
        var choice = new System.Collections.Generic.Dictionary<string, item.@this>();
        foreach (var word in dict.Entries(context))
        {
            var value = await word.Value();
            if (word.Name is "enum" or "const" or "default" or "examples") place.File.Add(word.Name, place);
            switch (word.Name)
            {
                case "type": (type, nullable) = Type(value, place); break;
                case "default": @default = value; break;
                case "enum" or "const": any[word.Name] = value; break;
                case "$ref": named = await Ref(value, place); break;
                case "$defs" when ReferenceEquals(dict, _opened[place.File].Root): break;
                case "$defs": throw place.Refused("`$defs` stands at the top of the file");
                case "allOf":
                    all = value is item.list.@this { CountRaw: > 0 } list ? list : throw place.Refused("`allOf` is a list of schemas");
                    break;
                case "anyOf" or "oneOf" or "not" or "if" or "then" or "else": choice[word.Name] = value; break;
                case "$schema" or "$id" or "$comment" or "title" or "description" or "examples" or "deprecated"
                    or "readOnly" or "writeOnly": break;
                default:
                    if (!_about.ContainsKey(word.Name)) throw place.Refused($"`{word.Name}` is no word plang takes");
                    about[word.Name] = value;
                    break;
            }
        }

        // a file, or a name in it, that is only another is still a type by its own name
        if (!isNamed && all == null && type == null && about.Count == 0 && any.Count == 0)
        {
            if (named is { } only && choice.Count == 0) return only with { Default = @default };
            // one type or null is that type
            if (named == null && of == null && choice.Count == 1 && choice.First() is { Key: "anyOf" or "oneOf" } pick
                && Options(pick.Key, pick.Value, place) is ([var option], true))
                return (await Schema(option.Schema, option.Place)) with { Nullable = true, Default = @default };
        }

        var property = new property.list.@this();
        var part = new System.Collections.Generic.List<Said>();
        if (named is { } first) part.Add(first);
        if (all != null)
            foreach (var (at, row) in all.Items(context).Index())
                part.Add(await Schema(await row.Value(), place.At("allOf", at.ToString()), of ?? property));

        // with no `type`, the words say it; none of them, any value
        var isSaid = type != null;
        type ??= types[about.Count == 0 ? "item" : _about[about.Keys.First()]];
        if (about.Keys.FirstOrDefault(word => _about[word] != type.Name) is { } other)
            throw place.Refused(isSaid ? $"`{other}` is no word of a {type.Name}"
                : $"it has the words of a {type.Name} and of a {_about[other]}: `{other}`");

        var rule = new System.Collections.Generic.List<global::app.type.rule.@this>();
        foreach (var (word, value) in about)
        {
            if (Rule(word, value, place) is { } one) rule.Add(one);
            if (word == "required") _required.Add((word, Names(word, value, place), of ?? property, place));
            if (word == "dependentRequired")
                foreach (var (has, needs) in Dependent(value, place)) _required.Add((word, [has, .. needs], of ?? property, place));
        }
        // the values it may be are made as what is sent is: one with a `format` is compared as its text
        var sent = part.Select(said => said.Type).Prepend(type).FirstOrDefault(said => !said.Polymorphic) ?? type;
        sent = _whole.IsText(sent) ? types["text"] : sent.Name != "number" ? types[sent.Name]
            : sent.kind.IsEmpty ? types["number"] : types["number"].Kinded(sent.kind.Name);
        foreach (var (word, value) in any)
        {
            var allowed = await Allowed(word, value, sent, place);
            // a null is taken when it is one of them
            nullable = allowed.Any(one => one.IsNull) && nullable != false;
            rule.Add(word == "const" ? new item.rule.@const(allowed[0]) : new item.rule.@enum(allowed));
        }

        // what each thing in it is, or what its text says
        (item.@this Schema, file.place.@this Place)? each = about.TryGetValue("items", out var items) ? (items, place.Row)
            : about.TryGetValue("additionalProperties", out var others) && others is item.dict.@this or item.@bool.@this { Value: true }
                ? (others, place.Each) : null;
        if (each is { } inside)
        {
            // `true` is any value, as a schema that says nothing is
            var read = inside.Schema is item.@bool.@this && type.Name == "dict" ? new Said(types["item"], null)
                : await Schema(inside.Schema, inside.Place);
            // a field holds that it may be null; a row has no field, so its type does
            type = _whole.Of(type, read.Nullable == true ? _whole.Nullable(read.Type, inside.Place) : read.Type, inside.Place);
        }
        else if (about.TryGetValue("format", out var format))
        {
            (type, var said) = Format(format, place);
            rule.AddRange(said);
        }

        foreach (var said in part)
        {
            // each that says so must take a null
            nullable = nullable == null ? said.Nullable : nullable & (said.Nullable ?? true);
            @default ??= said.Default;
        }
        if (choice.Count > 0)
        {
            var narrower = _whole.Narrower(type, rule, [.. part.Select(said => said.Type)], place);
            var beside = new global::app.type.@this(narrower.Family, narrower.kind.IsEmpty ? null : narrower.kind, false, null)
                { Schema = new written.@this(new(), [.. rule, .. part.SelectMany(said => said.Type.Schema?.Rule ?? [])]) };
            // a value that nothing else is said of, or only its type, is what it fits, and that is all it is
            var isAll = of == null && (narrower.Polymorphic || about.Count == 0 && any.Count == 0 && part.Count == 0);
            foreach (var word in new[] { "anyOf", "oneOf" })
            {
                if (!choice.TryGetValue(word, out var list)) continue;
                var (options, isNull) = Options(word, list, place);
                var said = new System.Collections.Generic.List<Said>();
                foreach (var option in options) said.Add(await Beside(option.Schema, option.Place));
                // a null is taken by one that takes it; one that says no type says nothing of it
                nullable ??= isNull || said.Exists(one => one.Nullable == true) ? true : said.TrueForAll(one => one.Nullable == false) ? false : null;
                var fits = said.ConvertAll(one => one.Type);
                rule.Add(word == "anyOf" ? new item.rule.anyOf(fits) : new item.rule.oneOf(fits));
            }
            if (choice.TryGetValue("not", out var never)) rule.Add(new item.rule.not((await Beside(never, place.At("not"), "not")).Type));
            choice.TryGetValue("then", out var then);
            choice.TryGetValue("else", out var @else);
            if (choice.TryGetValue("if", out var @if))
            {
                if (then == null && @else == null) throw place.Refused("`if` goes with a `then` or an `else`");
                rule.Add(new item.rule.@if((await Beside(@if, place.At("if"), "if")).Type,
                    then == null ? null : (await Beside(then, place.At("then"))).Type,
                    @else == null ? null : (await Beside(@else, place.At("else"))).Type));
            }
            else if (then != null || @else != null) throw place.Refused($"`{(then != null ? "then" : "else")}` goes with an `if`");

            // `asks` is the word that only asks whether the value fits it
            async System.Threading.Tasks.Task<Said> Beside(item.@this other, file.place.@this place, string? asks = null)
            {
                var fields = isAll && asks == null ? null : new property.list.@this();
                if (fields != null && asks != null) _asked[fields] = asks;
                var said = await Schema(other, place, fields);
                if (said.Default != null) throw place.Refused("`default` is for a field");
                if (fields != null) return said with { Type = _whole.Beside(beside, said.Type, fields, of ?? property, asks != null, place) };
                // no value could be both
                _whole.Narrower(narrower, [], [said.Type], place);
                return said;
            }
        }
        if (!isNamed && part.Count == 0 && rule.Count == 0 && !about.ContainsKey("properties")) return new(type, nullable, @default);

        var made = _whole.Type(type, property, rule, [.. part.Select(said => said.Type)], place, place.Name(types));
        if (about.TryGetValue("properties", out var properties))
        {
            if (properties is not item.dict.@this fields) throw place.Refused("`properties` is an object, each field's name and its schema");
            _unread.Enqueue(() => Fields(fields, made.Schema!, place));
        }
        return new(made, nullable, @default);
    }

    // The schemas `word` lists, each with where it stands, and whether null is one of them.
    private (System.Collections.Generic.List<(item.@this Schema, file.place.@this Place)> Option, bool IsNull) Options(string word, item.@this written,
        file.place.@this place)
    {
        var all = written is item.list.@this list
            ? list.Items(context).Select((row, at) => (Schema: row.Peek(), Place: place.At(word, at.ToString()))).ToList() : [];
        var option = all.FindAll(one => (one.Schema as item.dict.@this)?.Get("type", context)?.Peek() is not item.text.@this type || type.ToString() != "null");
        return option.Count > 0 ? (option, option.Count < all.Count)
            : throw place.Refused($"`{word}` is a list of schemas, one or more of them not null");
    }

    // Reads each field `written` says into `schema`.
    private async System.Threading.Tasks.Task Fields(item.dict.@this written, schema.@this schema, file.place.@this place)
    {
        foreach (var entry in written.Entries(context))
        {
            var said = await Schema(await entry.Value(), place.Of(entry.Name));
            schema.Property.Add(new property.@this { Name = entry.Name, Type = said.Type, Nullable = said.Nullable == true });
            schema.Written[entry.Name] = (said.Nullable, said.Default, place.Of(entry.Name));
        }
    }

    // The type `written` names, and whether null is taken too: a word, or a word and "null".
    private (global::app.type.@this Type, bool Nullable) Type(item.@this written, file.place.@this place)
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
            _ => throw place.Refused($"`type` is one of string, number, integer, boolean, object, array, and \"null\" beside it, not '{string.Join(", ", words)}'"),
        };
    }

    // The type a text's `format` says, and its rules. A closed list: a type that names something for the app to open is none
    // of it.
    private (global::app.type.@this Type, global::app.type.rule.@this[] Rule) Format(item.@this written, file.place.@this place)
    {
        var word = written is item.text.@this ? written.ToString()! : $"a {written.Type.Name}";
        switch (word)
        {
            case "email": return (types["text"], [new item.text.rule.email()]);
            case "uri": return (types["text"], [new item.text.rule.uri()]);
            case "date-time": return (types["datetime"], [new item.text.rule.format()]);
            case "date" or "time" or "duration" or "sensitive": return (types[word], [new item.text.rule.format()]);
            case "uuid": return (types["guid"], [new item.text.rule.format()]);
        }
        // by its mime (`text/markdown`), or as plang writes a type and its kind (`text/md`)
        if (word.Split('/') is [("text" or "image") and var family, var name]
            && (types.Format(word) ?? types[family].kind[name]) is { } kind && kind.Owner?.Name == family
            && schema.field.@this.Of(types.Of(kind, context)) is { } type)
            // an image has its rules as any field of it does
            return (type, type.Schema?.Rule ?? [new item.text.rule.format()]);
        throw place.Refused("`format` is one of date-time, date, time, duration, uuid, email, uri, sensitive, or what a text or an image "
            + $"holds, like image/gif, not '{word}'");
    }

    // The rule `word` writes; null for a word that says the type.
    private global::app.type.rule.@this? Rule(string word, item.@this value, file.place.@this place)
    {
        switch (word)
        {
            case "minLength": return new item.text.rule.minLength(Count(word, value, place));
            case "maxLength": return new item.text.rule.maxLength(Count(word, value, place));
            case "pattern":
                if (value is not item.text.@this) throw place.Refused("`pattern` is a regular expression");
                try { return new item.text.rule.pattern(value.ToString()!); }
                catch (System.Exception ex) when (ex is System.ArgumentException or System.NotSupportedException)
                {
                    throw place.Refused("`pattern` is no regular expression plang can run: it takes no lookahead, lookbehind or backreference");
                }
            case "minimum": return new item.number.rule.minimum(Number(word, value, place));
            case "maximum": return new item.number.rule.maximum(Number(word, value, place));
            case "exclusiveMinimum": return new item.number.rule.exclusiveMinimum(Number(word, value, place));
            case "exclusiveMaximum": return new item.number.rule.exclusiveMaximum(Number(word, value, place));
            case "multipleOf":
                var step = Number(word, value, place);
                return step > 0 ? new item.number.rule.multipleOf(step) : throw place.Refused("`multipleOf` is more than 0");
            case "minItems": return new item.list.rule.minItems(Count(word, value, place));
            case "maxItems": return new item.list.rule.maxItems(Count(word, value, place));
            case "uniqueItems": return Truth(word, value, place) ? new item.list.rule.uniqueItems() : null;
            case "minProperties": return new item.dict.rule.minProperties(Count(word, value, place));
            case "maxProperties": return new item.dict.rule.maxProperties(Count(word, value, place));
            case "required": return new item.dict.rule.@required(Names(word, value, place));
            case "dependentRequired": return new item.dict.rule.dependentRequired(Dependent(value, place));
            // a schema says what each of them is, which is the dict's kind
            case "additionalProperties": return value is item.dict.@this || Truth(word, value, place) ? null : new item.dict.rule.additionalProperties();
            default: return null;
        }
    }

    private System.Collections.Generic.List<string> Names(string word, item.@this written, file.place.@this place)
        => written is item.list.@this list ? list.Items(context).Select(row => row.Peek().ToString()!).ToList()
            : throw place.Refused(word == "required" ? "`required` is a list of the fields' names"
                : $"`{word}` is an object, a field's name and the list of those it needs");

    // The fields each field needs beside it.
    private System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>> Dependent(item.@this written, file.place.@this place)
        => (written as item.dict.@this)?.Entries(context).ToDictionary(entry => entry.Name, entry => Names("dependentRequired", entry.Peek(), place))
            ?? throw place.Refused("`dependentRequired` is an object, a field's name and the list of those it needs");

    private int Count(string word, item.@this value, file.place.@this place)
    {
        var count = Number(word, value, place);
        return count >= 0 && count.IsKind("int") ? (int)count : throw place.Refused($"`{word}` is a whole number, 0 or more");
    }

    private item.number.@this Number(string word, item.@this value, file.place.@this place)
        => value as item.number.@this ?? throw place.Refused($"`{word}` is a number");

    private bool Truth(string word, item.@this value, file.place.@this place)
        => (value as item.@bool.@this ?? throw place.Refused($"`{word}` is true or false")).Value;

    // The values `word` allows, each made a `type`.
    private async System.Threading.Tasks.Task<System.Collections.Generic.List<item.@this>> Allowed(string word, item.@this written,
        global::app.type.@this type, file.place.@this place)
    {
        System.Collections.Generic.IEnumerable<global::app.data.@this> values =
            word == "const" ? [new global::app.data.@this("", written, context: context)]
            : written is item.list.@this { CountRaw: > 0 } list ? list.Items(context)
            : throw place.Refused("`enum` is a list of the values it may be");
        var allowed = new System.Collections.Generic.List<item.@this>();
        foreach (var value in values)
        {
            if (value.Peek().IsNull) { allowed.Add(value.Peek()); continue; }
            allowed.Add(await new make.@this(context).Start(type, value)
                ?? throw place.Refused($"`{word}` has a value that is no {type.Name}"));
        }
        return allowed;
    }
}
