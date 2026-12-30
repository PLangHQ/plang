namespace app.module.route.type.address.segment.list;

/// <summary>The names of a route's address in order, read from the text a step writes. It says which paths the address
/// covers and what they give, and which of two addresses is the more exact.</summary>
internal sealed class @this
{
    private readonly List<segment.@this> _segment = [];
    private readonly string _text;

    /// <summary>The segments of <paramref name="text"/>, an address as a step writes it; one that is no address is refused,
    /// thrown, naming what is wrong in it.</summary>
    internal @this(string text, global::app.type.list.@this types)
    {
        _text = text;
        if (!text.StartsWith('/')) throw Refused($"an address begins with /, and '{text}' doesn't");
        var parser = new global::app.type.item.variable.parser.@this(text, types);
        for (var at = 1; at < text.Length; at++)
        {
            var variable = parser.Read(at);
            var from = at + (variable?.Text.Length ?? 0);
            var end = text.IndexOf('/', from) is var slash and >= 0 ? slash : text.Length;
            if (end > at) _segment.Add(variable == null ? Word(text[at..end], types) : Value(variable, text[from..end], types));
            at = end;
        }
    }

    /// <summary>What <paramref name="path"/> gives the address's values, each under its name and born in
    /// <paramref name="context"/>; null when the address doesn't cover it.</summary>
    internal IReadOnlyList<global::app.data.@this>? Given(global::app.module.webserver.type.path.@this path, global::app.actor.context.@this context)
    {
        if (path.Segment.Count != _segment.Count) return null;
        var given = new List<global::app.data.@this>();
        for (var i = 0; i < _segment.Count; i++)
            if (!_segment[i].Takes(path.Segment[i], given, context)) return null;
        return given;
    }

    /// <summary>Whether it covers the same paths as <paramref name="other"/>, whatever their values are named.</summary>
    internal bool IsSame(@this other)
        => _segment.Count == other._segment.Count && _segment.Zip(other._segment).All(pair => pair.First.IsSame(pair.Second));

    /// <summary>Below 0 when it is more exact than <paramref name="other"/>: at the first name they differ in, a word before
    /// a typed value, a typed value before a text. Two of different lengths never cover the same path, and stand by
    /// length.</summary>
    internal int CompareTo(@this other)
        => _segment.Count != other._segment.Count ? _segment.Count.CompareTo(other._segment.Count)
            : _segment.Zip(other._segment).Select(pair => pair.First.Rank.CompareTo(pair.Second.Rank)).FirstOrDefault(order => order != 0);

    // A word written out. What only looks like one is refused, since no path would ever be it.
    private segment.@this Word(string word, global::app.type.list.@this types)
    {
        if (new global::app.type.item.variable.parser.@this(word, types).Variable is [var variable, ..])
            throw Refused($"{variable.Text} in '{_text}' shares its place with other text: a value stands alone between two slashes");
        if (word is "." or ".." || word.Any(c => c is '%' or '*' or '?' or '#' or '\\' || char.IsControl(c)))
            throw Refused($"'{word}' in '{_text}' is no name in an address: it is written as the characters it is, with none of % * ? # \\");
        return new segment.word.@this(word);
    }

    // A value the request gives: a plain name of its own, then its type in parentheses when it has one.
    private segment.@this Value(global::app.type.item.variable.@this variable, string rest, global::app.type.list.@this types)
    {
        if (!variable.IsBare || global::app.type.item.variable.Reserved.IsReserved(variable.Name))
            throw Refused($"'{variable.Name}' in '{_text}' can't name a value: it has a plain name of its own, as %id%");
        if (_segment.OfType<segment.value.@this>().Any(value => string.Equals(value.Name, variable.Name, System.StringComparison.OrdinalIgnoreCase)))
            throw Refused($"'{variable.Name}' is in '{_text}' twice: each value has a name of its own");
        if (rest.Length == 0) return new segment.value.@this(variable.Name, types["text"]);
        if (rest is not ['(', .., ')'])
            throw Refused($"{variable.Text} in '{_text}' shares its place with other text: a value stands alone between two slashes");
        // what a visitor sends is made into a plain value only: a path or a goal would be one the visitor picks
        if (types[rest[1..^1]] is not { Name: "text" or "number" or "bool" or "datetime" } type)
            throw Refused($"{variable.Text}{rest} in '{_text}': a value in an address is a text, a number, a bool or a datetime");
        return type.Name == "number" ? new segment.value.number.@this(variable.Name, type) : new segment.value.@this(variable.Name, type);
    }

    private static global::app.error.AppException Refused(string why) => new(new global::app.error.@this(why, "AddressRefused", 400));
}
