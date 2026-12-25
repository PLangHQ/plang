namespace app.type.schema.make;

/// <summary>
/// One value being made a type that says what is in it: a walk over the value, each field and row read as it is made.
/// What doesn't fit is told in the one list the walk holds, and the walk goes on, so a program hears of all of it at
/// once. A value that can't be read is no value that doesn't fit: the read's own error ends the walk.
/// </summary>
internal sealed class @this(global::app.actor.context.@this context)
{
    /// <summary>What didn't fit.</summary>
    internal global::app.error.validation.list.@this Problem { get; } = new();

    /// <summary><paramref name="value"/> made a <paramref name="type"/>; null when it doesn't fit, said in
    /// <see cref="Problem"/>. <paramref name="place"/> is where it stands from the root, empty for the root.</summary>
    internal async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, global::app.data.@this value, string place = "")
    {
        var item = await value.Value();
        if (!value.Success) throw new global::app.error.AppException(value.Error!);
        // made by this type before: it fits
        if (item.Type.Is(type) && type.IsShaped) return item;
        if (type.Polymorphic) return item;
        if (item is item.sensitive.@this && type.Name != "sensitive")
        {
            Problem.Add(place, "type", $"is a secret, and must be {Must(type)}");
            return null;
        }
        // the whole may come as json's text; what is inside it is what it is
        if (place.Length == 0 && type.Name is "dict" or "list" && item is item.text.@this text) item = Json(text) ?? item;

        var made = (type.Name, item) switch
        {
            ("dict", item.dict.@this dict) => await Dict(type, dict, place),
            ("list", item.list.@this list) => await List(type, list, place),
            ("dict" or "list", _) or (_, { IsLeaf: false }) => null,
            _ => Leaf(type, item),
        };
        // what is inside has told its own
        if (made == null && !(type.Name == "dict" && item is item.dict.@this || type.Name == "list" && item is item.list.@this))
            Problem.Add(place, "type", $"must be {Must(type)}");
        return made;
    }

    private async System.Threading.Tasks.ValueTask<item.@this?> Dict(global::app.type.@this type, item.dict.@this dict, string place)
    {
        var made = new item.dict.@this(type);
        if (type.kind is item.dict.kind.element.@this { Element: var element })
        {
            foreach (var entry in dict.Entries(context))
                if (!(await Read(entry)).IsNull && await Start(element, entry, Under(place, entry.Name)) is { } value)
                    made = made.Set(entry.Name, value);
            return made;
        }
        // a dict that says no fields takes any
        if (type.Schema is not { } schema || schema.Property.Count == 0 && schema.Rule.Count == 0)
        {
            foreach (var entry in dict.Entries(context)) made = made.Set(entry);
            return made;
        }

        var refused = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var property in schema.Property)
        {
            // a null the schema doesn't take is as a field not sent
            var sent = dict.Get(property.Name, context);
            var isNull = sent == null || (await Read(sent)).IsNull;
            if (sent != null && isNull && property.Nullable)
                made = made.Set(property.Name, new item.@null.@this(property.Type));
            else if (isNull)
            {
                if (property.Default != null) made = made.Set(property.Name, property.Default);
            }
            else if (await Start(property.Type, sent!, Under(place, property.Name)) is { } value) made = made.Set(property.Name, value);
            else refused.Add(property.Name);
        }
        foreach (var rule in schema.Rule) rule.Check(dict, made, refused, name => Under(place, name), Problem);
        return made;
    }

    private async System.Threading.Tasks.ValueTask<item.@this?> List(global::app.type.@this type, item.list.@this list, string place)
    {
        if (type.kind is not item.list.kind.element.@this { Element: var element }) return list;
        var rows = new System.Collections.Generic.List<item.@this>();
        var at = 0;
        foreach (var row in list.Items(context))
            if (await Start(element, row, $"{place}[{at++}]") is { } value) rows.Add(value);
        return new item.list.@this(rows, type);
    }

    // A value of one piece, made by the type itself; null when the type refuses it.
    private item.@this? Leaf(global::app.type.@this type, item.@this value)
    {
        var data = new global::app.data.@this("", context: context);
        try { return value.IsNull ? null : type.Make(value, data); }
        catch (System.Exception refused) when (refused is global::app.error.AppException or System.FormatException
            or System.InvalidCastException or System.OverflowException or System.ArgumentException) { return null; }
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

    private string Under(string place, string name) => place.Length == 0 ? name : $"{place}.{name}";

    // What a value of the type is, for one who sent something else.
    private string Must(global::app.type.@this type) => type.Name switch
    {
        "number" when type.kind.Name == "long" => "a whole number",
        "number" => "a number",
        "bool" => "true or false",
        "text" => "a text",
        "date" => "a date, like 2026-12-24",
        "datetime" => "a date and a time, like 2026-12-24T10:00:00Z",
        "time" => "a time, like 12:30:00",
        "duration" => "a duration, like PT5M",
        "guid" => "a guid",
        "binary" => "bytes",
        "dict" => "an object of fields",
        "list" => "a list",
        _ => $"a {type.Name}",
    };
}
