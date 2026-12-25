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
    /// <paramref name="path"/>; one with no path is written where it is used.</summary>
    internal @this(property.list.@this property, IReadOnlyList<global::app.type.rule.@this> rule, item.path.@this? path = null)
    {
        Property = property;
        Rule = rule;
        Path = path;
    }

    /// <summary>What a schema file's name ends with.</summary>
    internal const string Extension = ".schema.json";

    /// <summary>The file it was read from; null for one written where it is used.</summary>
    public item.path.@this? Path { get; }

    /// <summary>The name a value of it goes by, its file's (<c>createUser.schema.json</c> is createUser); null with no
    /// file.</summary>
    public string? Name => Path?.Name.ToString()[..^Extension.Length];

    /// <summary>The fields, each with its type, whether it may be null, and what it is when it wasn't sent. None for the
    /// schema of a value that has no fields.</summary>
    public property.list.@this Property { get; }

    /// <summary>The rules a value keeps, beside its fields having their types.</summary>
    internal IReadOnlyList<global::app.type.rule.@this> Rule { get; }
}
