namespace app.type.schema.file.place;

/// <summary>Where in a schema's <paramref name="File"/> something is said: the json <paramref name="Pointer"/> to it
/// (<c>/properties/address</c>); empty for the whole.</summary>
internal readonly record struct @this(file.@this File, string Pointer)
{
    /// <summary>The place of the field <paramref name="name"/> in this.</summary>
    internal @this Of(string name) => At("properties", name);

    /// <summary>The place of the schema this has by <paramref name="name"/> under <c>$defs</c>.</summary>
    internal @this Named(string name) => At("$defs", name);

    /// <summary>The place of each row of this.</summary>
    internal @this Row => At("items");

    /// <summary>The place of each value of this, a dict of one type.</summary>
    internal @this Each => At("additionalProperties");

    /// <summary>The place further in that <paramref name="word"/> say, each a step.</summary>
    internal @this At(params string[] word)
        => this with { Pointer = Pointer + string.Concat(word.Select(one => "/" + one.Replace("~", "~0").Replace("/", "~1"))) };

    /// <summary>Whether <paramref name="other"/> is this place in another reading of the file.</summary>
    internal bool IsReadAgain(@this other)
        => !ReferenceEquals(File, other.File) && Pointer == other.Pointer && File.Path.Equals(other.File.Path);

    /// <summary>The field it is about, as a program writes its path (<c>address.rows[]</c>); empty for the whole. It doesn't
    /// tell which part of the field's schema (<c>anyOf</c>, <c>then</c>) it is.</summary>
    internal string Field
    {
        get
        {
            var path = new System.Text.StringBuilder();
            var word = Pointer.Split('/').Skip(1).Select(one => one.Replace("~1", "/").Replace("~0", "~")).ToArray();
            for (var at = 0; at < word.Length; at++)
                switch (word[at])
                {
                    case "properties": Add(word[++at]); break;
                    case "$defs": Add("$defs"); Add(word[++at]); break;
                    case "additionalProperties": Add("*"); break;
                    case "items": path.Append("[]"); break;
                    // which of them it is
                    case "allOf" or "anyOf" or "oneOf": at++; break;
                }
            return path.ToString();

            void Add(string name) => path.Append(path.Length == 0 ? "" : ".").Append(name);
        }
    }

    /// <summary>What is said here can't be used, and <paramref name="why"/>.</summary>
    internal global::app.error.DeclinedException Refused(string why)
        => new(new global::app.error.@this(
            $"{File.Path.Raw} is no schema plang can use{(Field is { Length: > 0 } field ? $", at `{field}`" : "")}: {why}", "SchemaInvalid", 400));
}
