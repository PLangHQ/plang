namespace app.type.schema;

/// <summary>
/// What data of a type looks like: the fields it has and the rules it keeps. A fact of a type, beside its kind — a
/// createUser is a dict with a schema. Read from a json schema file, or written in a step as its fields
/// (<c>as {name: text}</c>). Made once and never changed: a file that changed is read into a new one, and a value made
/// before keeps the one it was made by.
/// </summary>
public sealed class @this
{
    /// <summary>A schema of the fields <paramref name="property"/> and the rules <paramref name="rule"/>, read from
    /// <paramref name="path"/>, going by <paramref name="name"/>; one with no path is written where it is used. The fields
    /// and the rules are all of them, those of each <paramref name="part"/> it builds on too.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, item.path.@this? path = null, string? name = null,
        @this[]? part = null)
    {
        Property = property;
        Rule = rule;
        Path = path;
        Name = name;
        Part = part ?? [];
    }

    /// <summary>What a schema file's name ends with.</summary>
    internal const string Extension = ".schema.json";

    /// <summary>Whether <paramref name="name"/> is written as a schema's file is, not as a type's name. One that ends in
    /// <c>.json</c> alone is too, and its load says how to name it. Asked of every type read, so it makes nothing.</summary>
    internal static bool IsFile(string? name) => name?.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Whether <paramref name="written"/>, a type as it was written, has a schema: it is a file, or says a dict's
    /// fields, alone or as what a list or a dict is of. A word with a variable in it may say either, once it is filled in.
    /// It guards nothing: which file is read is judged where it would be opened.</summary>
    internal static bool Has(item.@this? written, global::app.actor.context.@this context)
    {
        // kind by kind, whatever the depth: one held in a variable can be nested deeper than the stack is
        for (; written is item.dict.@this type; written = type.Get("kind", context)?.Peek())
            if (type.Has("schema") || IsSaid(type.Get("name", context)?.Peek())) return true;
        return IsSaid(written);

        bool IsSaid(item.@this? word) => word is item.text.@this text && (text.HasVariable || IsFile(text.ToString()));
    }

    /// <summary>The file it was read from; null for one written where it is used.</summary>
    public item.path.@this? Path { get; }

    /// <summary>The name a value of it goes by, its file's (<c>createUser.schema.json</c> is createUser); the whole file
    /// name when the short one is a type of plang's (<c>event.schema.json</c>), whose word stays plang's. One a file has
    /// under <c>$defs</c> goes by its name there, and by none when that is a type of plang's. Null for one written where it
    /// is used.</summary>
    public string? Name { get; }

    /// <summary>The schemas it builds on, all of whose fields and rules every value of it has (<c>allOf</c>): an employee
    /// that builds on person is a person. They are named, never found by having the same fields.</summary>
    internal @this[] Part { get; }

    /// <summary>Whether a value of it is one of <paramref name="word"/>, the name of a schema: this one's, or of one it
    /// builds on.</summary>
    internal bool Is(string word)
        => string.Equals(Name, word, System.StringComparison.OrdinalIgnoreCase) || System.Array.Exists(Part, part => part.Is(word));

    /// <summary>Whether a value of it is one of the schema the file <paramref name="path"/> is.</summary>
    internal bool Is(item.path.@this path) => path.Equals(Path) || System.Array.Exists(Part, part => part.Is(path));

    /// <summary>Whether a value of it is one of <paramref name="schema"/>: this very one, or one it builds on.</summary>
    internal bool Is(@this schema) => ReferenceEquals(this, schema) || System.Array.Exists(Part, part => part.Is(schema));

    /// <summary>The fields, each with its type, whether it may be null, and what it is when it wasn't sent. None for the
    /// schema of a value that has no fields.</summary>
    public property.list.@this Property { get; }

    /// <summary>The field <paramref name="name"/> of a value that doesn't hold it (<c>data.IsUnsent</c>); null when it is
    /// no field.</summary>
    internal global::app.data.@this? Unsent(string name, global::app.actor.context.@this context)
        => Property[name] is { } field ? global::app.data.@this.NotFound(field.Name, field.Type, context) : null;

    /// <summary>Why <paramref name="value"/>, one of it, answers nothing for <paramref name="name"/>: the schema has no
    /// such field. Null for a schema that says no fields.</summary>
    internal global::app.data.@this? Unknown(string name, global::app.data.@this value)
        => Property.Count == 0 ? null : value.Context.Error(new global::app.error.VariableNotFound(
            $"{value.Path}.{name}", value.Path, Name ?? value.Type.Name, name));

    /// <summary>The rules a value keeps, beside its fields having their types. An array: they are walked for every value,
    /// and that makes nothing.</summary>
    internal global::app.type.rule.@this[] Rule { get; }
}
