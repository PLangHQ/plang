namespace app.type.schema.serializer;

/// <summary>
/// Says a type as json schema, for one outside plang who is to make a value of it (a model that is asked). What a file says
/// goes as the file was written, with its descriptions; a type written in a step, in the words <see cref="Reader"/> reads.
/// </summary>
internal sealed class Writer(global::app.actor.context.@this context)
{
    // The files the type is made of, each once, in the order they are named.
    private readonly System.Collections.Generic.List<file.@this> _file = [];

    /// <summary><paramref name="type"/> as text: json schema, then each file it names under its path. A file that writes out
    /// a value of a secret is refused.</summary>
    internal async System.Threading.Tasks.Task<string> Text(global::app.type.@this type)
    {
        var text = new System.Collections.Generic.List<string>();
        if (type.Schema?.Place is { Pointer: "" } place) Take(place.File);
        else
        {
            using var stream = new System.IO.MemoryStream();
            await context.App.type.list["text"].kind.Encode(stream, new global::app.data.@this("schema", Write(type), context: context), context);
            text.Add(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
        }
        Check(type);
        // one alone needs no name
        var isAlone = text.Count == 0 && _file.Count == 1;
        foreach (var file in _file)
            text.Add(isAlone ? file.Text : $"{new file.place.@this(file, "").Address(context)}:\n{file.Text}");
        return string.Join("\n\n", text);
    }

    /// <summary><paramref name="type"/> as a json schema's object; null for one no field may have.</summary>
    internal System.Collections.Generic.Dictionary<string, object?>? Write(global::app.type.@this type)
    {
        if (type.Schema?.Place is { } place)
        {
            Take(place.File);
            return new() { ["$ref"] = place.Address(context) };
        }
        // a schema that says nothing takes any value
        if (type.Polymorphic) return [];
        const string bytes = "bytes, as base64";
        switch (type.Name)
        {
            case "text": return Word("string", type.kind.IsEmpty ? null : $"text/{type.kind.Name}");
            case "number": return Word(type.kind.Name is "int" or "long" ? "integer" : "number");
            case "bool": return Word("boolean");
            case "date" or "time" or "duration" or "sensitive": return Word("string", type.Name);
            case "datetime": return Word("string", "date-time");
            case "guid": return Word("string", "uuid");
            // a file has no word for these two, so a sentence says it
            case "binary": return Word("string", about: bytes);
            case "image": return Word("string", type.kind.IsEmpty ? null : $"image/{type.kind.Name}", bytes);
            case "list":
                var list = Word("array");
                if (type.Element is { } row && Write(row) is { } items) list["items"] = items;
                return list;
            case "dict":
                var dict = Word("object");
                if (type.Element is { } value && Write(value) is { } each) dict["additionalProperties"] = each;
                if (type.Schema is { Property.Count: > 0 } schema)
                    dict["properties"] = schema.Property.ToDictionary(field => field.Name, field => (object?)Write(field.Type));
                return dict;
            default: return null;
        }

        System.Collections.Generic.Dictionary<string, object?> Word(string word, string? format = null, string? about = null)
        {
            var said = new System.Collections.Generic.Dictionary<string, object?> { ["type"] = word };
            if (format != null) said["format"] = format;
            if (about != null) said["description"] = about;
            return said;
        }
    }

    // `file` and those it names, all the way.
    private void Take(file.@this file)
    {
        if (_file.Exists(one => one.Path.Equals(file.Path))) return;
        _file.Add(file);
        foreach (var name in file.Names) Take(name);
    }

    // Refuses a file that writes out a value of a secret, or of what holds one, since what is sent shows it. A field may be
    // a secret by one file and have its `examples` in another, so it is asked of each value, with all that is said of it. A
    // file is sent whole, so what `type` uses nothing of is asked too.
    private void Check(global::app.type.@this type)
    {
        var asked = new System.Collections.Generic.HashSet<string>();
        Walk([type], [], asked);
        foreach (var file in _file)
            foreach (var (name, said) in file.Says)
                Walk([said.Type!], [name.Length == 0 ? new(file, "") : new file.place.@this(file, "").Named(name)], asked);
    }

    // Asks one value, which `each` says something of and which is described at `place`, then its fields and its rows. Two
    // files may name each other, so what was `asked` is asked once.
    private void Walk(System.Collections.Generic.IEnumerable<global::app.type.@this> each,
        System.Collections.Generic.IEnumerable<file.place.@this> place, System.Collections.Generic.HashSet<string> asked)
    {
        // the very types: two that are equal may say different things of it
        var type = new System.Collections.Generic.HashSet<global::app.type.@this>(
            each.SelectMany(one => (one.Schema?.Every() ?? []).Prepend(one)), System.Collections.Generic.ReferenceEqualityComparer.Instance);
        if (!type.Any(one => IsSecret(one, []))) return;
        // a place under which no value is written says nothing
        var at = place.Concat(type.SelectMany(one => one.Schema?.All ?? []).Select(schema => schema.Place).OfType<file.place.@this>().Select(Value))
            .Distinct().Where(one => one.File.Value.Exists(value => IsIn(Value(value.Place), one))).ToList();
        if (!asked.Add(string.Join(' ', type.Select(Number).Order()) + "|" + string.Join(' ', at.Select(one => $"{Number(one.File)}{one.Pointer}").Order())))
            return;

        foreach (var one in at)
            foreach (var (word, stands) in one.File.Value)
                if (string.Equals(Value(stands).Pointer, one.Pointer, System.StringComparison.OrdinalIgnoreCase))
                    throw new global::app.error.DeclinedException(new global::app.error.@this(
                        $"{one.File.Path.Raw} is sent as it is written, and its `{word}`{(stands.Field is { Length: > 0 } field ? $" at `{field}`" : "")} "
                            + "holds a secret's value: leave it out of the file", "SecretInside", 400));

        foreach (var name in type.SelectMany(one => one.Schema?.Property.Select(field => field.Name) ?? [])
            .Distinct(System.StringComparer.OrdinalIgnoreCase).ToList())
            Walk(type.Select(one => one.Field(name)?.Type).OfType<global::app.type.@this>(), at.Select(one => one.Of(name)), asked);
        Walk(type.Select(one => one.Element).OfType<global::app.type.@this>(), at.SelectMany(one => new[] { one.Row, one.Each }), asked);
    }

    // Where the value that `place` is about is described: the same for each part of a schema that says something of it
    // (`allOf`, `if`), wherever in the schema the part stands.
    private schema.file.place.@this Value(file.place.@this place)
    {
        var word = place.Word;
        var value = new file.place.@this(place.File, "");
        for (var at = 0; at < word.Length; at++)
            switch (word[at])
            {
                case "properties" or "$defs": value = value.At(word[at], word[++at]); break;
                case "items" or "additionalProperties": value = value.At(word[at]); break;
                // which of them it is follows
                case "allOf" or "anyOf" or "oneOf": at++; break;
            }
        return value;
    }

    // Whether `inner` is `outer` or stands in it, in one file.
    private bool IsIn(file.place.@this inner, file.place.@this outer)
        => inner.Pointer.StartsWith(outer.Pointer, System.StringComparison.OrdinalIgnoreCase)
            && (inner.Pointer.Length == outer.Pointer.Length || inner.Pointer[outer.Pointer.Length] == '/');

    // A number for each type and file the walk meets, to tell what was asked.
    private int Number(object one) => _number.TryGetValue(one, out var number) ? number : _number[one] = _number.Count;

    private readonly System.Collections.Generic.Dictionary<object, int> _number = new(System.Collections.Generic.ReferenceEqualityComparer.Instance);

    // Whether a value of `type` is a secret, or has one in it. A type may have itself in it: each schema is asked once.
    private bool IsSecret(global::app.type.@this type, System.Collections.Generic.HashSet<schema.@this> asked)
        => type.Name == "sensitive" || type.Element is { } element && IsSecret(element, asked)
            || type.Schema is { } schema && asked.Add(schema)
                && (schema.Property.Any(field => IsSecret(field.Type, asked)) || schema.Every().Any(part => IsSecret(part, asked)));
}
