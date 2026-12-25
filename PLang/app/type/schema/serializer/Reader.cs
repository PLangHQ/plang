namespace app.type.schema.serializer;

/// <summary>
/// Reads one json schema file into the type it says. Every word is taken, or refused by its name and where it stands: a
/// word passed over would be a rule nobody checks. Nothing else of what the file holds is told.
/// </summary>
internal sealed class Reader(item.path.@this path, global::app.type.list.@this types, global::app.actor.context.@this context)
{
    /// <summary>The type the file's content, <paramref name="root"/>, says.</summary>
    internal async System.Threading.Tasks.Task<global::app.type.@this> Read(item.dict.@this root)
    {
        var read = await Property(root, "", "");
        if (read.Default != null) throw Refused("`default` is for a field", "");
        // what the whole is, holding the file
        return new global::app.type.@this(read.Type.Family, read.Type.kind.IsEmpty ? null : read.Type.kind, false, null)
        {
            Schema = new(read.Type.Schema?.Property ?? new(), read.Type.Schema?.Rule ?? [], path),
        };
    }

    // One schema in the file, as the property `name` it says: its type, whether it may be null, its default.
    private async System.Threading.Tasks.Task<property.@this> Property(item.@this written, string name, string place)
    {
        if (written is not item.dict.@this schema) throw Refused("a schema is an object", place);

        global::app.type.@this? type = null;
        var nullable = false;
        global::app.data.@this? @default = null;
        // the words of an object and of an array, by who they are for
        var about = new System.Collections.Generic.Dictionary<string, item.@this>();
        foreach (var word in schema.Entries(context))
        {
            var value = await word.Value();
            switch (word.Name)
            {
                case "type": (type, nullable) = Type(value, place); break;
                case "default": @default = word; break;
                case "properties" or "required" or "additionalProperties" or "items": about[word.Name] = value; break;
                case "$schema" or "$id" or "$comment" or "title" or "description" or "examples" or "deprecated"
                    or "readOnly" or "writeOnly": break;
                default: throw Refused($"`{word.Name}` is no word plang takes", place);
            }
        }

        // with no `type`, the words say it; none of them, any value
        var isList = about.ContainsKey("items");
        if (isList && about.Count > 1) throw Refused("it has the words of an array and of an object", place);
        type ??= about.Count == 0 ? types["item"] : isList ? types["list"] : types["dict"];
        foreach (var word in about.Keys)
            if (type.Name != (isList ? "list" : "dict")) throw Refused($"`{word}` is no word of a {type.Name}", place);

        if (isList)
        {
            var element = (await Property(about["items"], "", $"{place}[]")).Type;
            type = new global::app.type.@this(type, new item.list.kind.element.@this(type, element), false, null);
        }
        else if (about.Count > 0) type = await Dict(type, about, place);

        return new property.@this { Name = name, Type = type, Nullable = nullable, Default = Default(@default, type, place) };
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

    // The dict with its fields and its rules.
    private async System.Threading.Tasks.Task<global::app.type.@this> Dict(global::app.type.@this type,
        System.Collections.Generic.Dictionary<string, item.@this> words, string place)
    {
        var property = new property.list.@this();
        if (words.TryGetValue("properties", out var properties))
        {
            if (properties is not item.dict.@this named) throw Refused("`properties` is an object, each field's name and its schema", place);
            foreach (var field in named.Entries(context))
                property.Add(await Property(await field.Value(), field.Name, place.Length == 0 ? field.Name : $"{place}.{field.Name}"));
        }

        var rule = new System.Collections.Generic.List<global::app.type.rule.@this>();
        if (words.TryGetValue("required", out var required))
        {
            if (required is not item.list.@this list) throw Refused("`required` is a list of the fields' names", place);
            var names = list.Items(context).Select(row => row.Peek().ToString()!).ToList();
            if (names.Find(name => property[name] is null) is { } unknown)
                throw Refused($"`required` names '{unknown}', which `properties` doesn't have", place);
            rule.Add(new item.dict.rule.@required(names));
        }
        if (words.TryGetValue("additionalProperties", out var additional))
        {
            if (additional is not item.@bool.@this takes) throw Refused("`additionalProperties` is true or false", place);
            if (!takes.Value) rule.Add(new item.dict.rule.additionalProperties(
                property.Select(field => field.Name).ToHashSet(System.StringComparer.OrdinalIgnoreCase)));
        }
        return new global::app.type.@this(type, null, false, null) { Schema = new(property, rule) };
    }

    // What the field is when it wasn't sent, made by the field's own type; null when the file says none.
    private item.@this? Default(global::app.data.@this? written, global::app.type.@this type, string place)
    {
        if (written == null) return null;
        var data = new global::app.data.@this("", context: context);
        return (type.Polymorphic ? written.Peek() : type.Make(written.Peek(), data))
            ?? throw Refused($"`default` is no {type}", place);
    }

    private global::app.error.DeclinedException Refused(string why, string place)
        => new(new global::app.error.@this(
            $"{path.Raw} is no schema plang can use{(place.Length == 0 ? "" : $", at `{place}`")}: {why}", "SchemaInvalid", 400));
}
