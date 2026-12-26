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
    /// and the rules are all of them, those of <paramref name="on"/> too: every schema it builds on, all the way, each
    /// once. A file says it at <paramref name="place"/>.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, item.path.@this? path = null, string? name = null,
        System.Collections.Generic.IReadOnlyList<@this>? on = null, bool nullable = false, file.place.@this? place = null)
    {
        Place = place;
        Nullable = nullable;
        Property = property;
        Rule = rule;
        Path = path;
        Name = name;
        All = [this, .. on ?? []];
        Said = this;
    }

    /// <summary>The schema of a value that is one of <paramref name="all"/> at once, and says nothing of its own; or null
    /// too, when <paramref name="nullable"/>. It goes by the name of <paramref name="top"/>, the one of them that builds on
    /// all the others. A file says that it is all of them at <paramref name="place"/>.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, @this[] all, bool nullable, @this? top,
        file.place.@this? place)
    {
        Place = place;
        Property = property;
        Rule = rule;
        Path = top?.Path;
        Name = top?.Name;
        All = all;
        Nullable = nullable;
        Said = this;
    }

    /// <summary>The schema of one value of <paramref name="said"/>, which has the fields <paramref name="property"/> and the
    /// rules <paramref name="rule"/>: those of the parts that applied to the value too. The value is one of
    /// <paramref name="all"/>.</summary>
    internal @this(@this said, property.list.@this property, global::app.type.rule.@this[] rule, @this[] all)
        : this(property, rule, all, false, said, said.Place)
        => Said = said.Said;

    /// <summary>Where a file says it; null for one written where it is used, and for one that only a value's own parts put
    /// together.</summary>
    internal schema.file.place.@this? Place { get; }

    /// <summary>What was written: this very one, or for one value's, with the fields of the parts that applied to it, the one
    /// the value was made by. Two values of one schema have one type, whichever parts applied.</summary>
    internal @this Said { get; }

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

    /// <summary>Every written schema a value of it is one of, each once: itself, and those it builds on, all the way
    /// (<c>allOf</c>), so an employee that builds on person is a person. They are named, never found by having the same
    /// fields.</summary>
    internal @this[] All { get; }

    /// <summary>Whether a value of it is one of <paramref name="word"/>, the name of a schema.</summary>
    internal bool Is(string word) => System.Array.Exists(All, one => string.Equals(one.Name, word, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether a value of it is one of the schema the file <paramref name="path"/> is.</summary>
    internal bool Is(item.path.@this path) => System.Array.Exists(All, one => path.Equals(one.Path));

    /// <summary>Whether a value of it is one of <paramref name="schema"/>: of every one that is of, and no null where that
    /// takes none. One value's asks what was written, as <c>as</c> does, so two equal ones answer alike.</summary>
    internal bool Is(@this schema)
        => ReferenceEquals(this, schema) || (schema.Said.Nullable || !Nullable)
            && System.Array.TrueForAll(schema.Said.All, asked => System.Array.Exists(All, asked.IsSame));

    /// <summary>Whether this and <paramref name="other"/> are one: the very same; what one place in a file said, read twice;
    /// or two written where they are used that have the same fields. Schemas are told apart by themselves where they are put
    /// together: several may stand at one place there, each saying more than the last.</summary>
    internal bool IsSame(@this other)
        => ReferenceEquals(this, other) || (Place, other.Place) switch
        {
            ({ } place, { } its) => place.IsReadAgain(its),
            (null, null) => Rule.SequenceEqual(other.Rule) && Property.Count == other.Property.Count
                && Property.All(field => other.Property[field.Name] is { } its && field.Nullable == its.Nullable && field.Type.Equals(its.Type)),
            _ => false,
        };

    /// <summary>Whether a row of a list, or a value of a dict of one type, may be null, held as a null of its type. A field
    /// that may be says so itself (<c>property.Nullable</c>).</summary>
    internal bool Nullable { get; }

    /// <summary>The fields, each with its type, whether it may be null, and what it is when it wasn't sent. None for the
    /// schema of a value that has no fields.</summary>
    public property.list.@this Property { get; }

    /// <summary>What a file writes of a field and the field can't tell, for a schema that builds on this one: whether it
    /// takes a null (null when it doesn't say), and its default as it was written, and where.</summary>
    internal System.Collections.Generic.Dictionary<string, (bool? Nullable, item.@this? Default, file.place.@this Place)> Written { get; }
        = new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>The field <paramref name="name"/> of a value that doesn't hold it (<c>data.IsUnsent</c>), be it one that only a
    /// <c>then</c> or an <c>else</c> names, whichever applies to the value; null when it is no field.</summary>
    internal global::app.data.@this? Unsent(string name, global::app.actor.context.@this context)
        => Of(name) is { } type ? global::app.data.@this.NotFound(Property[name]?.Name ?? name, type, context) : null;

    /// <summary>The type of the field <paramref name="name"/>, with all that is said of it whichever parts apply to the value;
    /// null when it is no field.</summary>
    internal global::app.type.@this? Of(string name)
    {
        System.Collections.Generic.List<global::app.type.@this> each =
            [.. Side().Select(side => side.Field(name)).Prepend(Property[name]).OfType<property.@this>().Select(field => field.Type)];
        // the one with something in it: a part that only says the field is there says nothing of it
        if (each.Find(type => type.Schema != null) is not { Schema: { } its } type) return each.FirstOrDefault();
        global::app.type.rule.@this[] rule = [.. each.Where(one => one.Schema != null && !ReferenceEquals(one, type)).Distinct()
            .Select(one => new item.rule.side(one))];
        return rule.Length == 0 ? type : new(type.Family, type.kind.IsEmpty ? null : type.kind, false, type.Template)
            { Schema = new(its, its.Property, [.. rule, .. its.Rule], its.All) };
    }

    /// <summary>The types a <c>then</c> or an <c>else</c> says a value of it is besides, whether they apply to one or not,
    /// theirs too, each once. An option of an <c>anyOf</c> is none of them: a value that isn't it hasn't its fields.</summary>
    internal System.Collections.Generic.List<global::app.type.@this> Side() => _side ??= Through(rule => !rule.Names);

    private System.Collections.Generic.List<global::app.type.@this>? _side;

    /// <summary>The types a value of it may be besides, whether they apply to one or not: those its rules may have apply,
    /// and theirs, all the way, each once. Found at the first ask, once the whole file is read.</summary>
    internal System.Collections.Generic.List<global::app.type.@this> Parts() => _parts ??= Through(_ => true);

    private System.Collections.Generic.List<global::app.type.@this>? _parts;

    /// <summary>The types that say anything of a value of it, but for the one it is of: its parts, and what its rules and
    /// theirs only ask about.</summary>
    internal System.Collections.Generic.IEnumerable<global::app.type.@this> Every()
        => Parts().Concat(Parts().Select(part => part.Schema).OfType<@this>().Prepend(this).SelectMany(one => one.Rule)
            .Select(rule => rule.Asks).OfType<global::app.type.@this>());

    /// <summary>The parts that say something of the field <paramref name="name"/>. When the value has it by itself
    /// (<paramref name="isField"/>), one that only says it is there says nothing.</summary>
    internal System.Collections.Generic.List<global::app.type.@this> Naming(string name, bool isField)
        => Parts().FindAll(part => isField ? Says(part, name) : part.Field(name) != null);

    /// <summary>Whether which of its parts apply to a value may turn on what is in the field <paramref name="name"/>.</summary>
    internal bool IsAsked(string name)
        => Parts().Select(part => part.Schema).OfType<@this>().Prepend(this).SelectMany(one => one.Rule)
            .Any(rule => Says(rule.Asks, name) || rule.Names && rule.Parts.Any(part => Says(part, name)));

    // Whether `type` says more of the field `name` than that it is there or not.
    private bool Says(global::app.type.@this? type, string name)
        => type?.Field(name) is { } field && (!field.Type.Polymorphic || field.Type.Schema != null);

    /// <summary>Whether a value of it has no field but those it names.</summary>
    internal bool IsClosed => System.Array.Exists(Rule, rule => rule.Closes);

    /// <summary>Whether it names no field, and a value of it takes any.</summary>
    internal bool IsAny => Property.Count == 0 && !IsClosed;

    /// <summary>Whether it says nothing of the value itself, so no change to one could break it.</summary>
    internal bool IsSilent => Property.Count == 0 && System.Array.TrueForAll(Rule, rule => rule.IsOutside);

    /// <summary>Whether all it says of the value itself is which one of several it is (<c>anyOf</c>).</summary>
    internal bool IsChoice => Property.Count == 0 && System.Array.TrueForAll(Rule, rule => rule.Names || rule.IsOutside);

    // The parts of the rules that `takes` picks, and theirs, all the way, each once.
    private System.Collections.Generic.List<global::app.type.@this> Through(System.Func<global::app.type.rule.@this, bool> takes)
    {
        System.Collections.Generic.List<global::app.type.@this> parts = [];
        System.Collections.Generic.HashSet<@this> asked = [this];
        Of(this);
        return parts;

        void Of(@this schema)
        {
            foreach (var rule in schema.Rule.Where(takes))
                foreach (var part in rule.Parts)
                {
                    if (part.Schema != null && !asked.Add(part.Schema)) continue;
                    parts.Add(part);
                    if (part.Schema != null) Of(part.Schema);
                }
        }
    }

    /// <summary>The rules a value keeps, beside its fields having their types. An array: they are walked for every value,
    /// and that makes nothing.</summary>
    internal global::app.type.rule.@this[] Rule { get; }
}
