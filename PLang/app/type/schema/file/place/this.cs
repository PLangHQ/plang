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

    /// <summary>Whether <paramref name="other"/> is this place, however often the file was read.</summary>
    internal bool IsSame(@this other) => Pointer == other.Pointer && File.Path.Equals(other.File.Path);

    /// <summary>Whether this is <paramref name="other"/> or stands in it. A field's name is the same in capitals or not.</summary>
    internal bool IsIn(@this other)
        => ReferenceEquals(File, other.File) && Pointer.StartsWith(other.Pointer, System.StringComparison.OrdinalIgnoreCase)
            && (Pointer.Length == other.Pointer.Length || Pointer[other.Pointer.Length] == '/');

    /// <summary>The place of the value that what stands here is about: the same for each part of a schema that says
    /// something of it (<c>allOf</c>, <c>if</c>), wherever in the schema the part stands.</summary>
    internal @this Value
    {
        get
        {
            var word = Word;
            var value = this with { Pointer = "" };
            for (var at = 0; at < word.Length; at++)
                switch (word[at])
                {
                    case "properties" or "$defs": value = value.At(word[at], word[++at]); break;
                    case "items" or "additionalProperties": value = value.At(word[at]); break;
                    // which of them it is follows
                    case "allOf" or "anyOf" or "oneOf": at++; break;
                }
            return value;
        }
    }

    /// <summary>The steps of the pointer, each as the file writes it.</summary>
    internal string[] Word => [.. Pointer.Split('/').Skip(1).Select(one => one.Replace("~1", "/").Replace("~0", "~"))];

    /// <summary>The name a value of what stands here goes by: the file's, or its name under <c>$defs</c>. plang's own code
    /// asks a type by its word (<c>image</c>, <c>goal</c>), so none goes by a word of <paramref name="types"/>: the file goes
    /// by its whole name then, and the other by none. Null for any other place.</summary>
    internal string? Name(global::app.type.list.@this types)
    {
        var full = File.Path.Name.ToString();
        var name = Word switch { [] => full[..^schema.@this.Extension.Length], ["$defs", var one] => one, _ => null };
        return name == null || !types.Contains(name) ? name : Pointer.Length == 0 ? full : null;
    }

    /// <summary>How a kept type writes it: the file from the root of the app <paramref name="context"/> is of, and the
    /// pointer after a <c>#</c> (<c>/users/createUser.schema.json#/properties/address</c>). No <c>#</c> stands in a pointer
    /// written so, so the last one divides them.</summary>
    internal string Address(global::app.actor.context.@this context)
    {
        var path = File.Path.Relative(context).ToString();
        // the name of a folder may look like a file and a `#`
        return Pointer.Length == 0 && !path.Contains(schema.@this.Extension + "#", System.StringComparison.OrdinalIgnoreCase) ? path
            : $"{path}#{Pointer.Replace("%", "%25").Replace("#", "%23")}";
    }

    /// <summary>The field it is about, as a program writes its path (<c>address.rows[]</c>); empty for the whole. It doesn't
    /// tell which part of the field's schema (<c>anyOf</c>, <c>then</c>) it is.</summary>
    internal string Field
    {
        get
        {
            var path = new System.Text.StringBuilder();
            var word = Word;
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
