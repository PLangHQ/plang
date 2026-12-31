namespace app.module.route.type.address.segment.list;

/// <summary>The names of an address in order, read from the text a step writes: a route's, or the pattern an event is bound
/// on. It says which paths the address covers and what they give, and which of two addresses is the more exact.</summary>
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
            if (end > at) _segment.Add(variable == null ? Name(text[at..end], types) : Value(variable, text[from..end], types));
            at = end;
        }
    }

    /// <summary>Whether a <c>*</c> is in it: it is then the address of many, each a path of its own.</summary>
    internal bool HasStar => _segment.Any(each => each is glob.@this or folder.@this);

    /// <summary>Whether its first name is the word <paramref name="name"/>, written out.</summary>
    internal bool Begins(string name) => _segment is [word.@this first, ..] && first.Covers(name);

    /// <summary>What <paramref name="path"/> gives the address's values, each under its name and born in
    /// <paramref name="context"/>; null when the address doesn't cover it.</summary>
    internal IReadOnlyList<global::app.data.@this>? Given(global::app.module.webserver.type.path.@this path, global::app.actor.context.@this context)
    {
        var given = new List<global::app.data.@this>();
        return Fits(path.Segment, given, (segment, name) => segment.Takes(name, given, context)) ? given : null;
    }

    /// <summary>Whether what is bound on it holds for <paramref name="path"/>: the paths it covers, whatever its values'
    /// types are, and the folder they are in (<c>/order/*</c> holds for <c>/order</c>).</summary>
    internal bool Covers(global::app.module.webserver.type.path.@this path)
        => Fits(path.Segment, [], (segment, name) => segment.Covers(name))
           || Fits([.. path.Segment, ""], [], (segment, name) => segment.Covers(name));

    // Whether the names of a path, in order, are the segments' own: each takes one, and ** any number. One that takes no
    // more goes back to the last **, which takes a name more, and what was given since is dropped.
    private bool Fits(IReadOnlyList<string> name, List<global::app.data.@this> given, System.Func<segment.@this, string, bool> takes)
    {
        int at = 0, next = 0, many = -1, taken = 0, before = 0;
        while (next < name.Count)
        {
            if (at < _segment.Count && _segment[at].IsMany) (many, taken, before) = (at++, next, given.Count);
            else if (at < _segment.Count && takes(_segment[at], name[next])) (at, next) = (at + 1, next + 1);
            else if (many >= 0)
            {
                (at, next) = (many + 1, ++taken);
                given.RemoveRange(before, given.Count - before);
            }
            else return false;
        }
        return _segment.Skip(at).All(each => each.IsMany);
    }

    /// <summary>Whether it covers the same paths as <paramref name="other"/>, whatever their values are named.</summary>
    internal bool IsSame(@this other)
        => _segment.Count == other._segment.Count && _segment.Zip(other._segment).All(pair => pair.First.IsSame(pair.Second));

    public override bool Equals(object? obj) => obj is @this other && IsSame(other);

    public override int GetHashCode()
    {
        var hash = new System.HashCode();
        foreach (var each in _segment) hash.Add(each.Hash);
        return hash.ToHashCode();
    }

    public override string ToString() => _text;

    /// <summary>Below 0 when it is more exact than <paramref name="other"/>, as the first name they differ in says: a word, a
    /// typed value, a value, a name with a <c>*</c> in it, <c>*</c>, <c>**</c>. Where one ends and the other goes on, the one
    /// that ends is the more exact (<c>/img</c> before <c>/img/**</c>), but for one that ends with <c>**</c>, which is
    /// everything there (<c>/img/**/a.png</c> before <c>/img/**</c>).</summary>
    internal int CompareTo(@this other)
    {
        var same = _segment.Zip(other._segment).Select(pair => pair.First.CompareTo(pair.Second)).FirstOrDefault(order => order != 0);
        if (same != 0 || _segment.Count == other._segment.Count) return same;
        if (_segment.Count > other._segment.Count) return -other.CompareTo(this);
        return _segment is [.., { IsMany: true }] ? 1 : -1;
    }

    // A name written out, with a * in it or not. What only looks like one is refused, since no path would ever be it.
    private segment.@this Name(string name, global::app.type.list.@this types)
    {
        if (new global::app.type.item.variable.parser.@this(name, types).Variable is [var variable, ..])
            throw Refused($"{variable.Text} in '{_text}' shares its place with other text: a value stands alone between two slashes");
        if (name == "**") return new segment.folder.@this();
        if (name.Contains("**")) throw Refused($"'{name}' in '{_text}': ** stands alone between two slashes, for the folders there");
        if (name is "." or ".." || name.Any(c => c is '%' or '?' or '#' or '\\' or '{' or '}' || char.IsControl(c)))
            throw Refused($"'{name}' in '{_text}' is no name in an address: a value is written %name%, and a name as the characters it is, with none of % ? # \\ {{ }}");
        return name.Contains('*') ? new segment.glob.@this(name) : new segment.word.@this(name);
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
