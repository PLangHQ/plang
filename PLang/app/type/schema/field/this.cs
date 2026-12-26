namespace app.type.schema.field;

/// <summary>
/// One type being read as it was <paramref name="written"/>, with the fields and the kinds in it: it holds who wrote the
/// whole, and where the read stands. The types a field may have are a closed list, not every type plang has: what is sent
/// is made the field's type, and some types name something for the app to open (a text made a variable is the program's
/// variable of that name, one made a file is the app's file).
/// </summary>
internal sealed class @this(item.@this written, global::app.type.list.@this types, list.@this schemas,
    global::app.actor.context.@this context)
{
    // plang's names a step may write for a field, each with what a value of it must be. A constant, the same for every app.
    private static readonly System.Collections.Frozen.FrozenDictionary<string, string> _must =
        System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(new System.Collections.Generic.Dictionary<string, string>
        {
            ["text"] = "a text",
            ["number"] = "a number",
            ["bool"] = "true or false",
            ["date"] = "a date, like 2026-12-24",
            ["datetime"] = "a date and a time, like 2026-12-24T10:00:00Z",
            ["time"] = "a time, like 12:30:00",
            ["duration"] = "a duration, like PT5M",
            ["guid"] = "a guid",
            ["binary"] = "bytes",
            ["image"] = "an image, its bytes as base64",
            ["sensitive"] = "a secret",
            ["dict"] = "an object of fields",
            ["list"] = "a list",
        });

    // Whether the step itself wrote the whole, with no variable in it: the type's reader answers one of the type `type`.
    private readonly bool _isStep = written.Type.Name == "type";

    // The fields the read stands in, from the root.
    private readonly System.Collections.Generic.List<string> _place = [];

    /// <summary>The type a field said to be <paramref name="type"/> has, a list of another all the way in; null when no
    /// field may have it. Any value stays any value, and is held as it came. An image has its rule there: it is made of
    /// its own bytes, never of a file's name.</summary>
    internal static global::app.type.@this? Of(global::app.type.@this type)
    {
        if (type.Polymorphic) return type;
        if (!_must.ContainsKey(type.Name)) return null;
        if (type.Name == "image" && type.Schema == null)
            return new(type.Family, type.kind.IsEmpty ? null : type.kind, false, null) { Schema = new written.@this(new(), [new item.image.rule.format()]) };
        // what a dict is of was asked when the dict's kind was made
        if (type.kind is not item.list.kind.element.@this { Element: var element }) return type;
        return Of(element) is not { } field ? null
            : ReferenceEquals(field, element) ? type
            : new(type.Family, type.Family.kind.Coin(field), false, null);
    }

    /// <summary>How deep a type may be nested in another, as data may.</summary>
    internal const int Deepest = 64;

    /// <summary>What a value of <paramref name="type"/> must be, for one who sent something else
    /// (<c>a whole number</c>).</summary>
    internal static string Must(global::app.type.@this type)
        => type.Name == "number" && type.kind.Name == "long" ? "a whole number"
            : type.Name == "image" && !type.kind.IsEmpty ? $"a {type.kind.Name} image, its bytes as base64"
            : _must[type.Name];

    /// <summary>The type that was written: a name, a schema's file, or a type with its kind or its fields
    /// (<c>{name: "dict", schema: {street: "text"}}</c>). Anything else declines, naming the word and the field.</summary>
    internal System.Threading.Tasks.Task<global::app.type.@this> Start() => Read(written);

    // How many types the read stands in.
    private int _deep;

    private async System.Threading.Tasks.Task<global::app.type.@this> Read(item.@this type)
    {
        if (_deep == Deepest) throw Refused($"the type is nested deeper than {Deepest}");
        _deep++;
        var read = await Written(type);
        _deep--;
        return read;
    }

    private async System.Threading.Tasks.Task<global::app.type.@this> Written(item.@this type)
    {
        if (type is item.text.@this text) return await Named(text.ToString());
        if (type is not item.dict.@this dict)
            throw Refused($"a type is written as its name or {{name, kind, schema}}, and this is a {type.Type.Name}");

        item.@this? name = null, kind = null, fields = null;
        foreach (var word in dict.Entries(context))
        {
            var value = await word.Value();
            switch (word.Name)
            {
                case "name": name = value; break;
                case "kind": kind = value; break;
                case "schema": fields = value; break;
                default: throw Refused($"a type has no '{word.Name}' here. It is written with: name, kind, schema");
            }
        }
        if (name is not item.text.@this) throw Refused("a type is written with its name");
        if (schema.@this.IsFile(name.ToString()) && (kind != null || fields != null))
            throw Refused($"a schema's file says all there is of its type: it takes no '{(kind != null ? "kind" : "schema")}'");
        var named = await Named(name.ToString()!);
        if (kind != null && fields != null) throw Refused($"'{name}' takes a 'kind' or a 'schema', not both");
        if (fields != null) return await Fields(named, fields);
        if (kind is null or { IsNull: true }) return named;
        if (named.Name == "number" && kind is item.text.@this && named.kind[kind.ToString()!] is { } precision)
            return named.Kinded(precision.Name);
        return named.kind.Coin(await Read(kind)) is { } coined ? new global::app.type.@this(named, coined, false, null)
            : throw Refused($"a {named.Name} of kind '{kind}' is no type a field may have");
    }

    // A type by its name alone, or the type a schema's file is. What a variable holds could come from outside, and its
    // sender would pick which file is read: so the name is judged here, as it is when the file would be opened.
    private async System.Threading.Tasks.Task<global::app.type.@this> Named(string name)
    {
        if (schema.@this.IsFile(name))
            return _isStep ? await schemas.Load(name, context)
                : throw Refused("a schema's file is named by the step itself, never by a variable");
        // any value is said by a file that gives no type, and has no name here
        return types.Contains(name) && Of(types[name]) is { Polymorphic: false } type ? type
            : throw Refused($"'{name}' is no type a field may have. It is one of: {string.Join(", ", _must.Keys.Order())}, or a schema's file");
    }

    // A dict of the fields that were written, each with its type; none is required.
    private async System.Threading.Tasks.Task<global::app.type.@this> Fields(global::app.type.@this type, item.@this fields)
    {
        if (type.Name != "dict" || fields is not item.dict.@this dict) throw Refused("fields are a dict's, each a name and its type");
        var property = new property.list.@this();
        foreach (var field in dict.Entries(context))
        {
            _place.Add(field.Name);
            property.Add(new global::app.type.property.@this { Name = field.Name, Type = await Read(await field.Value()) });
            _place.RemoveAt(_place.Count - 1);
        }
        return new global::app.type.@this(type, null, false, null) { Schema = new written.@this(property, []) };
    }

    private global::app.error.DeclinedException Refused(string why)
        => new(new global::app.error.@this(_place.Count == 0 ? why : $"the field `{string.Join(".", _place)}`: {why}", "SchemaInvalid", 400));
}
