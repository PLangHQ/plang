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

    /// <summary>Who asks: what a rule reads the values with.</summary>
    internal global::app.actor.context.@this Context => context;

    /// <summary><paramref name="value"/> made a <paramref name="type"/>; null when it doesn't fit, said in
    /// <see cref="Problem"/>.</summary>
    internal async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, global::app.data.@this value)
        => await Start(type, await Read(value));

    // Made, then asked each rule its type has.
    private async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, item.@this item)
    {
        // the whole may come as json's text; what is inside it is what it is
        if (_place.Count == 0 && type.Name is "dict" or "list" && item is item.text.@this text) item = Json(text) ?? item;
        if (item.IsNull && Null(type, item) is { } held) return held;
        var made = await Made(type, item);
        if (made != null && type.Schema != null)
            foreach (var rule in type.Schema.Rule) rule.Check(item, made, this);
        return made;
    }

    // What a row or a value of `type` is when `sent`, a null, came; null when none of its rules takes one.
    private item.@this? Null(global::app.type.@this type, item.@this sent)
    {
        if (type.Schema != null)
            foreach (var rule in type.Schema.Rule)
                if (rule.From(sent, type, this) is { } held) return held;
        return null;
    }

    private async System.Threading.Tasks.ValueTask<item.@this?> Made(global::app.type.@this type, item.@this item)
    {
        if (type.Polymorphic) return item;
        if (item is item.sensitive.@this && type.Name != "sensitive")
        {
            Problem.Add(Place(), "type", $"is a secret, and must be {field.@this.Must(type)}");
            return null;
        }
        // a dict and a list tell what is wrong inside them, and are made of the rest
        if (type.Name == "dict" && item is item.dict.@this dict) return await Dict(type, dict);
        if (type.Name == "list" && item is item.list.@this list) return await List(type, list);

        // a structure is made nothing else, but one that is the type already (an image) is its own content
        var content = type.Name is "dict" or "list" || item.IsNull || !item.IsLeaf && item.Type.Name != type.Name ? null : item;
        if (type.Schema != null)
            foreach (var rule in type.Schema.Rule) content = content == null ? null : rule.From(content, type, this);
        var made = content == null ? null : type.Make(content, _refusal ??= new global::app.data.@this("", context: context));
        // the bytes say which kind of image it is
        if (made is item.image.@this image && !type.kind.IsEmpty && image.Type.kind.Name != type.kind.Name) made = null;
        // json has no word for NaN, or for a number with no end
        var isWritable = (made as item.number.@this)?.BoxedValue switch
        {
            double number => double.IsFinite(number),
            float number => float.IsFinite(number),
            System.Half number => System.Half.IsFinite(number),
            _ => true,
        };
        // it holds the schema that is asked of it, with the kind it was made: a class says nothing of schemas
        if (made != null && isWritable)
            return type.Schema == null || ReferenceEquals(made.Type.Schema, type.Schema) ? made
                : made.Retype(type.Kinded(made.Type.kind.IsEmpty ? null : made.Type.kind.Name));
        _refusal = null;
        var isFormat = type.Schema?.Rule.Any(rule => rule is global::app.type.item.text.rule.format) == true;
        Problem.Add(Place(), isFormat ? "format" : "type", $"must be {field.@this.Must(type)}");
        return null;
    }

    // Where a type says why it refuses a value; one for the walk until a type has.
    private global::app.data.@this? _refusal;

    // The value of the field `name`, or of the row `at`, made a `type`.
    private async System.Threading.Tasks.ValueTask<item.@this?> Inside(global::app.type.@this type, item.@this item, string? name, int at = 0)
    {
        _place.Add((name, at));
        // counted before it is walked: what is sent could be nested deeper than the stack is
        var isDeeper = _place.Count >= field.@this.Deepest && !item.IsLeaf;
        if (isDeeper) Problem.Add(Place(), "type", $"is nested deeper than {field.@this.Deepest}");
        var made = isDeeper ? null : await Start(type, item);
        _place.RemoveAt(_place.Count - 1);
        return made;
    }

    private async System.Threading.Tasks.ValueTask<item.@this> Dict(global::app.type.@this type, item.dict.@this dict)
    {
        // filled whole before the dict is made of it: a dict changed is a new dict
        var entries = new System.Collections.Generic.Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
        var each = type.kind as item.dict.kind.element.@this;
        // a dict that says neither its fields nor what each is takes any
        if (each == null && type.Schema is not { Property.Count: > 0 })
        {
            foreach (var entry in dict.Entries(context)) entries[entry.Name] = entry;
            return new item.dict.@this(entries, type);
        }

        foreach (var property in type.Schema?.Property ?? [])
        {
            var item = dict.Get(property.Name, context) is { } sent ? await Read(sent) : null;
            // a null the schema doesn't take is as a field not sent
            if (item is { IsNull: true } && property.Nullable) entries[property.Name] = new item.@null.@this(property.Type);
            else if (item is null or { IsNull: true })
            {
                if (property.Default != null) entries[property.Name] = property.Default;
            }
            else if (await Inside(property.Type, item, property.Name) is { } value) entries[property.Name] = value;
        }
        // a dict of one type takes any name, beside the fields its schema has
        if (each != null)
            foreach (var entry in dict.Entries(context))
            {
                if (type.Schema?.Property[entry.Name] != null) continue;
                // of any value: as it came, unread
                if (each.IsAny) { entries[entry.Name] = entry; continue; }
                var item = await Read(entry);
                // a null its type doesn't take is as a value not sent
                if (item.IsNull && Null(each.Element, item) == null) continue;
                if (await Inside(each.Element, item, entry.Name) is { } value) entries[entry.Name] = value;
            }
        return new item.dict.@this(entries, type);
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

    /// <summary>The value the walk stands at breaks <paramref name="rule"/>.</summary>
    internal void Tell(global::app.type.rule.@this rule, string message) => Problem.Add(Place(), rule.Word, message);

    /// <summary>The field <paramref name="name"/>, of the dict the walk stands in, breaks <paramref name="rule"/>.</summary>
    internal void Tell(string name, global::app.type.rule.@this rule, string message)
        => Problem.Add(Place(name), rule.Word, message);

    /// <summary>Whether something is told of the field <paramref name="name"/> already.</summary>
    internal bool IsTold(string name)
    {
        var place = Place(name);
        return Problem.Items().Any(problem => problem.Field == place);
    }

    private string Place(string name) => _place.Count == 0 ? name : $"{Place()}.{name}";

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
