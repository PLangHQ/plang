namespace app.type.schema.make;

/// <summary>
/// One value being made a type that says what is in it: a walk over the value, each field and row read as it is made.
/// What doesn't fit is told in the one list the walk holds, and the walk goes on, so a program hears of all of it at
/// once. A value that can't be read is no value that doesn't fit: the read's own error ends the walk. A value made by the
/// type before is walked like any other: a field may have been set since.
/// </summary>
internal sealed class @this(global::app.actor.context.@this context)
{
    /// <summary>What didn't fit.</summary>
    internal global::app.error.validation.list.@this Problem { get; } = new();

    // Where the walk stands, from the root: a field's name, or a row's number. Written out only when a problem is told.
    private readonly System.Collections.Generic.List<(string? Name, int At)> _place = [];

    /// <summary><paramref name="value"/> made a <paramref name="type"/>; null when it doesn't fit, said in
    /// <see cref="Problem"/>.</summary>
    internal async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, global::app.data.@this value)
        => await Start(type, await Read(value));

    private async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, item.@this item)
    {
        if (type.Polymorphic) return item;
        if (item is item.sensitive.@this && type.Name != "sensitive")
        {
            Problem.Add(Place(), "type", $"is a secret, and must be {field.@this.Must(type)}");
            return null;
        }
        // the whole may come as json's text; what is inside it is what it is
        if (_place.Count == 0 && type.Name is "dict" or "list" && item is item.text.@this text) item = Json(text) ?? item;

        // a dict and a list tell what is wrong inside them, and are made of the rest
        if (type.Name == "dict" && item is item.dict.@this dict) return await Dict(type, dict);
        if (type.Name == "list" && item is item.list.@this list) return await List(type, list);

        var made = type.Name is "dict" or "list" || !item.IsLeaf || item.IsNull ? null
            : type.Make(item, _refusal ??= new global::app.data.@this("", context: context));
        // a number json has no word for (NaN, one with no end) is none here
        var isNumber = (made as item.number.@this)?.BoxedValue switch
        {
            double number => double.IsFinite(number),
            float number => float.IsFinite(number),
            System.Half number => System.Half.IsFinite(number),
            _ => true,
        };
        if (made != null && isNumber) return made;
        _refusal = null;
        Problem.Add(Place(), "type", $"must be {field.@this.Must(type)}");
        return null;
    }

    // Where a type says why it refuses a value; one for the walk until a type has.
    private global::app.data.@this? _refusal;

    // The value of the field `name`, or of the row `at`, made a `type`.
    private async System.Threading.Tasks.ValueTask<item.@this?> Inside(global::app.type.@this type, item.@this item, string? name, int at = 0)
    {
        _place.Add((name, at));
        var made = await Start(type, item);
        _place.RemoveAt(_place.Count - 1);
        return made;
    }

    private async System.Threading.Tasks.ValueTask<item.@this> Dict(global::app.type.@this type, item.dict.@this dict)
    {
        // filled whole before the dict is made of it: a dict changed is a new dict
        var entries = new System.Collections.Generic.Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
        if (type.kind is item.dict.kind.element.@this { Element: var element })
        {
            foreach (var entry in dict.Entries(context))
                if (await Read(entry) is { IsNull: false } item && await Inside(element, item, entry.Name) is { } value)
                    entries[entry.Name] = value;
            return new item.dict.@this(entries, type);
        }
        // a dict that says no fields takes any
        if (type.Schema is not { } schema || schema.Property.Count == 0 && schema.Rule.Count == 0)
        {
            foreach (var entry in dict.Entries(context)) entries[entry.Name] = entry;
            return new item.dict.@this(entries, type);
        }

        // the fields already told of
        System.Collections.Generic.HashSet<string>? refused = null;
        foreach (var property in schema.Property)
        {
            var item = dict.Get(property.Name, context) is { } sent ? await Read(sent) : null;
            // a null the schema doesn't take is as a field not sent
            if (item is { IsNull: true } && property.Nullable) entries[property.Name] = new item.@null.@this(property.Type);
            else if (item is null or { IsNull: true })
            {
                if (property.Default != null) entries[property.Name] = property.Default;
            }
            else if (await Inside(property.Type, item, property.Name) is { } value) entries[property.Name] = value;
            else (refused ??= new(System.StringComparer.OrdinalIgnoreCase)).Add(property.Name);
        }
        var made = new item.dict.@this(entries, type);
        foreach (var rule in schema.Rule) rule.Check(dict, made, refused, this);
        return made;
    }

    private async System.Threading.Tasks.ValueTask<item.@this> List(global::app.type.@this type, item.list.@this list)
    {
        // one that says nothing of its rows is only named by its schema
        if (type.kind is not item.list.kind.element.@this { Element: var element })
            return type.Schema == null ? list : new item.list.@this(list.Items(context), type);
        var rows = new System.Collections.Generic.List<item.@this>();
        var at = 0;
        foreach (var row in list.Items(context))
            if (await Inside(element, await Read(row), null, at++) is { } value) rows.Add(value);
        return new item.list.@this(rows, type);
    }

    /// <summary>The field <paramref name="name"/>, of the dict the walk stands in, breaks <paramref name="rule"/>.</summary>
    internal void Tell(string name, global::app.type.rule.@this rule, string message)
        => Problem.Add(_place.Count == 0 ? name : $"{Place()}.{name}", rule.Word, message);

    // Where the walk stands, as a problem says it: `items[2].count`, `[1].id`, empty for the value itself.
    private string Place()
    {
        var place = new System.Text.StringBuilder();
        foreach (var (name, at) in _place)
        {
            if (name == null) { place.Append('[').Append(at).Append(']'); continue; }
            if (place.Length > 0) place.Append('.');
            place.Append(name);
        }
        return place.ToString();
    }

    private item.@this? Json(item.text.@this text)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(text.ToString());
            return context.Json.Parse(document.RootElement.Clone()) as item.@this;
        }
        catch (System.Text.Json.JsonException) { return null; }
    }

    private async System.Threading.Tasks.ValueTask<item.@this> Read(global::app.data.@this value)
    {
        var item = await value.Value();
        return value.Success ? item : throw new global::app.error.AppException(value.Error!);
    }
}
