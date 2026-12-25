namespace app.type.schema.field;

/// <summary>
/// The types a field of a schema may have, and the one place a field's type is read. A closed list, not every type
/// plang has: what is sent is made the field's type, and some types name something for the app to open (a text made a
/// variable is the program's variable of that name, one made a file is the app's file).
/// </summary>
internal sealed class @this
{
    private readonly global::app.type.list.@this _types;
    private readonly list.@this _schemas;

    internal @this(global::app.type.list.@this types, list.@this schemas)
    {
        _types = types;
        _schemas = schemas;
    }

    // plang's names a step may write for a field; a dict and a list are read below, by what they hold
    private readonly System.Collections.Frozen.FrozenSet<string> _name = System.Collections.Frozen.FrozenSet.ToFrozenSet(
        ["text", "number", "bool", "date", "datetime", "time", "duration", "guid", "binary", "sensitive", "dict", "list"]);

    /// <summary>Whether <paramref name="name"/> is a type of plang's a field may have.</summary>
    internal bool Takes(string name) => _types.Contains(name) && _name.Contains(_types[name].Name);

    /// <summary>The type json schema's <paramref name="word"/> names (<c>"type": "integer"</c>); null for a word that
    /// names none.</summary>
    internal global::app.type.@this? Json(string word) => word switch
    {
        "string" => _types["text"],
        "number" => _types["number"],
        "integer" => _types["number"].Kinded("long"),
        "boolean" => _types["bool"],
        "object" => _types["dict"],
        "array" => _types["list"],
        _ => null,
    };

    /// <summary>The type a step wrote, <paramref name="written"/>: a name, a schema's file, or a type with its kind or
    /// its fields (<c>{name: "dict", schema: {street: "text"}}</c>). <paramref name="place"/> is the field it is for,
    /// empty for the step's type itself. Anything else declines, naming the word and the field.</summary>
    internal async System.Threading.Tasks.Task<global::app.type.@this> Read(item.@this written, string place,
        global::app.actor.context.@this context)
    {
        if (written is item.text.@this text) return await Named(text.ToString(), place, context);
        if (written is not item.dict.@this dict)
            throw Refused($"a type is written as its name or {{name, kind, schema}}, and this is a {written.Type.Name}", place);

        item.@this? name = null, kind = null, fields = null;
        foreach (var word in dict.Entries(context))
        {
            var value = await word.Value();
            switch (word.Name)
            {
                case "name": name = value; break;
                case "kind": kind = value; break;
                case "schema": fields = value; break;
                default: throw Refused($"a type has no '{word.Name}' here. It is written with: name, kind, schema", place);
            }
        }
        if (name is not item.text.@this) throw Refused("a type is written with its name", place);
        var type = await Named(name.ToString()!, place, context);
        if (kind != null && fields != null) throw Refused($"'{name}' has a kind or fields, not both", place);
        if (fields != null) return await Fields(type, fields, place, context);
        if (kind is null or { IsNull: true }) return type;
        return type.Name switch
        {
            "list" => new global::app.type.@this(type, new item.list.kind.element.@this(type, await Read(kind, place, context)), false, null),
            "dict" => new global::app.type.@this(type, new item.dict.kind.element.@this(type, await Read(kind, place, context)), false, null),
            "number" when kind is item.text.@this && type.kind[kind.ToString()!] is { } precision => type.Kinded(precision.Name),
            _ => throw Refused($"a {type.Name} of kind '{kind}' is no type a field may have", place),
        };
    }

    // A type by its name alone, or the type a schema's file is.
    private async System.Threading.Tasks.Task<global::app.type.@this> Named(string name, string place, global::app.actor.context.@this context)
    {
        if (_schemas.IsFile(name)) return await _schemas.Load(name, context);
        return Takes(name) ? _types[name]
            : throw Refused($"'{name}' is no type a field may have. It is one of: {string.Join(", ", _name.Order())}, or a schema's file", place);
    }

    // A dict of the fields a step wrote, each with its type; none is required.
    private async System.Threading.Tasks.Task<global::app.type.@this> Fields(global::app.type.@this type, item.@this fields,
        string place, global::app.actor.context.@this context)
    {
        if (type.Name != "dict" || fields is not item.dict.@this dict) throw Refused("fields are a dict's, each a name and its type", place);
        var property = new property.list.@this();
        foreach (var field in dict.Entries(context))
            property.Add(new global::app.type.property.@this
            {
                Name = field.Name,
                Type = await Read(await field.Value(), place.Length == 0 ? field.Name : $"{place}.{field.Name}", context),
            });
        return new global::app.type.@this(type, null, false, null) { Schema = new(property, []) };
    }

    private global::app.error.DeclinedException Refused(string why, string place)
        => new(new global::app.error.@this(place.Length == 0 ? why : $"the field `{place}`: {why}", "SchemaInvalid", 400));
}
