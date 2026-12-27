namespace app.type.schema.file;

/// <summary>
/// One schema file as it was read: the types it says, and the files it names. A change in any of those makes it another,
/// since its type is made of theirs. Every app under the one that keeps it shares it, so it holds nothing of the app that
/// read it.
/// </summary>
/// <remarks>One with no <paramref name="stat"/> is only named, by the address of a kept type, and has no
/// <paramref name="bytes"/>.</remarks>
internal sealed class @this(item.path.@this path, item.path.@this.StatInfo? stat = null, byte[]? bytes = null)
{
    /// <summary>Where it is.</summary>
    internal item.path.@this Path => path;

    /// <summary>Its characters, as they were when its types were read. Made at the first ask.</summary>
    internal string Text => _text ??= System.Text.Encoding.UTF8.GetString(
        bytes ?? throw new System.InvalidOperationException($"the schema {path.Raw} is only named, and its text is asked")).TrimStart('\uFEFF');
    private string? _text;

    // Where it writes out values something may have, and by which word.
    private readonly System.Collections.Generic.List<(string Word, place.@this Place)> _literal = [];

    /// <summary>It writes out a value something may have at <paramref name="place"/>, by <paramref name="word"/>: an
    /// <c>enum</c>, a <c>const</c>, a <c>default</c> or <c>examples</c>.</summary>
    internal void Add(string word, place.@this place) => _literal.Add((word, place));

    /// <summary>Whether it writes out a value of what <paramref name="place"/> is about, or of anything in that.</summary>
    internal bool Writes(place.@this place) => _literal.Exists(literal => literal.Place.Value.IsIn(place));

    /// <summary>The first value it writes out of what <paramref name="place"/> is about: by which word, and where. Null for
    /// none.</summary>
    internal (string Word, place.@this Place)? Literal(place.@this place)
    {
        foreach (var literal in _literal)
            if (string.Equals(literal.Place.Value.Pointer, place.Pointer, System.StringComparison.OrdinalIgnoreCase)) return literal;
        return null;
    }

    private readonly System.Collections.Generic.Dictionary<string, (global::app.type.@this? Type, bool? Nullable, int Deep)> _says = [];

    /// <summary>The types it says, each with whether a null is taken too (null when it doesn't say) and how many schemas
    /// deep it is: the file's own under the empty name, the others under theirs in <c>$defs</c>. One with no type yet is
    /// being read.</summary>
    internal System.Collections.Generic.IReadOnlyDictionary<string, (global::app.type.@this? Type, bool? Nullable, int Deep)> Says => _says;

    /// <summary>It says <paramref name="type"/> by <paramref name="name"/>, <paramref name="deep"/> schemas deep; null while
    /// that is read.</summary>
    internal void Set(string name, global::app.type.@this? type, bool? nullable = null, int deep = 0) => _says[name] = (type, nullable, deep);

    private readonly System.Collections.Generic.List<@this> _names = [];

    /// <summary>The files it names (<c>$ref</c>).</summary>
    internal System.Collections.Generic.IReadOnlyList<@this> Names => _names;

    /// <summary>It names <paramref name="file"/>.</summary>
    internal void Add(@this file) => _names.Add(file);

    /// <summary>Whether one of its types goes by <paramref name="word"/>.</summary>
    internal bool Has(string word)
        => Says.Values.Any(said => string.Equals(said.Type?.Schema?.Name, word, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>The type of the value it says at <paramref name="pointer"/>; null when it has no such place. It is found
    /// through the types, never through the json: a field that only the parts of an <c>allOf</c> say is a field of the whole,
    /// and one inside what a <c>$ref</c> names is reached through it.</summary>
    internal global::app.type.@this? At(string pointer)
    {
        var word = new place.@this(this, pointer).Word;
        var (type, at) = word is ["$defs", var name, ..] ? (Says.GetValueOrDefault(name).Type, 2) : (Says[""].Type, 0);
        // the schema stood in: the type's own, but in a part of an `allOf`, which is no type
        var schema = type?.Schema;
        while (type != null && at < word.Length)
        {
            var to = at + (word[at] is "properties" or "allOf" or "anyOf" or "oneOf" ? 2 : 1);
            var here = new place.@this(this, "").At(word[..System.Math.Min(to, word.Length)]).Pointer;
            switch (word[at])
            {
                case "properties" when to <= word.Length: type = schema?.Of(word[at + 1]); schema = type?.Schema; break;
                case "items" or "additionalProperties": type = type.Element; schema = type?.Schema; break;
                case "allOf": schema = schema?.All.FirstOrDefault(Stands); break;
                // one that is that or null is that
                default:
                    if (schema != null && Stands(schema)) break;
                    type = schema?.Rule.SelectMany(rule => rule.Parts.Append(rule.Asks)).OfType<global::app.type.@this>()
                        .FirstOrDefault(part => part.Schema != null && Stands(part.Schema));
                    schema = type?.Schema;
                    break;
            }
            at = to;

            bool Stands(schema.@this one) => one.Place is { } place && ReferenceEquals(place.File, this) && place.Pointer == here;
        }
        return type;
    }

    /// <summary>Whether it and every file it names, all the way, are as they were read.</summary>
    internal System.Threading.Tasks.Task<bool> IsCurrent(global::app.actor.context.@this context) => IsCurrent(context, []);

    // Two files may name each other: each is asked once.
    private async System.Threading.Tasks.Task<bool> IsCurrent(global::app.actor.context.@this context, System.Collections.Generic.HashSet<@this> asked)
    {
        if (!asked.Add(this)) return true;
        var now = await path.Stat(context);
        if (!now.Success || await now.Value() is not { } found || stat?.Same(found) != true) return false;
        foreach (var file in Names)
            if (!await file.IsCurrent(context, asked)) return false;
        return true;
    }
}
