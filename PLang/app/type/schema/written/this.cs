namespace app.type.schema.written;

/// <summary>A schema as a file or a step says it, or as several of those say together.</summary>
internal sealed class @this : schema.@this
{
    /// <summary>A schema of the fields <paramref name="property"/> and the rules <paramref name="rule"/>, which a file says at
    /// <paramref name="place"/>; one with no place is written where it is used. The fields and the rules are all of them,
    /// those of <paramref name="on"/> too: every schema it builds on, all the way, each once. It goes by
    /// <paramref name="name"/>, or as <paramref name="top"/> does.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, string? name = null,
        System.Collections.Generic.IReadOnlyList<schema.@this>? on = null, bool nullable = false, file.place.@this? place = null,
        schema.@this? top = null) : base(place, top, name)
    {
        Fields = property;
        Rule = rule;
        Nullable = nullable;
        All = [this, .. on ?? []];
    }

    /// <summary>The schema of a value that is one of <paramref name="all"/> at once, and says nothing of its own; or null
    /// too, when <paramref name="nullable"/>. It goes by the name of <paramref name="top"/>, the one of them that builds on
    /// all the others. A file says that it is all of them at <paramref name="place"/>.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, schema.@this[] all, bool nullable, schema.@this? top,
        file.place.@this? place) : base(place, top)
    {
        Fields = property;
        Rule = rule;
        Nullable = nullable;
        All = all;
    }

    private protected override property.list.@this Fields { get; }
    internal override global::app.type.rule.@this[] Rule { get; }
    internal override bool Nullable { get; }
    internal override schema.@this[] All { get; }
    internal override whole.@this.Known? Known => _known;

    private readonly whole.@this.Known? _known;

    /// <summary>One that says what <paramref name="schema"/> does, of a list of fields of its own and with the rules
    /// <paramref name="rule"/>, and knows <paramref name="known"/> of others. It stands at <paramref name="place"/> and goes by
    /// the name of <paramref name="top"/>.</summary>
    internal @this(schema.@this schema, global::app.type.rule.@this[] rule, whole.@this.Known known, file.place.@this? place, schema.@this top)
        : base(place, top)
    {
        Fields = new();
        foreach (var field in schema.Property) Fields.Add(field);
        foreach (var (name, written) in schema.Written) Written[name] = written;
        Rule = rule;
        Nullable = schema.Nullable;
        // it is one of its own too: put together with another, what it knows is kept
        All = [this, .. schema.All];
        _known = known;
    }
}
