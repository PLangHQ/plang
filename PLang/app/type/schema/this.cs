namespace app.type.schema;

/// <summary>
/// What data of a type looks like: the fields it has and the rules it keeps. A fact of a type, beside its kind — a
/// createUser is a dict with a schema. Read from a json schema file, or written in a step as its fields
/// (<c>as {name: text}</c>). Made once and never changed: a file that changed is read into a new one, and a value made
/// before keeps the one it was made by.
/// </summary>
public sealed class @this
{
    /// <summary>A schema of the fields <paramref name="property"/> and the rules <paramref name="rule"/>, which a file says at
    /// <paramref name="place"/>; one with no place is written where it is used. The fields and the rules are all of them,
    /// those of <paramref name="on"/> too: every schema it builds on, all the way, each once. It goes by
    /// <paramref name="name"/>, or as <paramref name="top"/> does.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, string? name = null,
        System.Collections.Generic.IReadOnlyList<@this>? on = null, bool nullable = false, file.place.@this? place = null, @this? top = null)
    {
        Place = place;
        By = Named(top, place);
        Name = top?.Name ?? name;
        _nullable = nullable;
        _property = property;
        _rule = rule;
        _all = [this, .. on ?? []];
        Said = this;
    }

    /// <summary>The schema of a value that is one of <paramref name="all"/> at once, and says nothing of its own; or null
    /// too, when <paramref name="nullable"/>. It goes by the name of <paramref name="top"/>, the one of them that builds on
    /// all the others. A file says that it is all of them at <paramref name="place"/>.</summary>
    internal @this(property.list.@this property, global::app.type.rule.@this[] rule, @this[] all, bool nullable, @this? top,
        file.place.@this? place)
    {
        Place = place;
        By = Named(top, place);
        Name = top?.Name;
        _property = property;
        _rule = rule;
        _all = all;
        _nullable = nullable;
        Said = this;
    }

    /// <summary>The schema of one value of <paramref name="said"/>, which has the fields <paramref name="property"/> and the
    /// rules <paramref name="rule"/>: those of the parts that applied to the value too. The value is one of
    /// <paramref name="all"/>. It stands at <paramref name="place"/>, or where <paramref name="said"/> does.</summary>
    internal @this(@this said, property.list.@this property, global::app.type.rule.@this[] rule, @this[] all, file.place.@this? place = null)
        : this(property, rule, all, false, said, place ?? said.Place)
        => Said = said.Said;

    /// <summary>The schema of a field in one value's: it says what that of <paramref name="put"/> does, and stands where
    /// <paramref name="on"/> does, the schema of that field whichever parts apply. Its own fields stand where that one's
    /// do.</summary>
    private @this(global::app.type.@this put, @this on)
    {
        var its = put.Schema!;
        Place = on.Place;
        By = on.By;
        Name = on.Name;
        Put = put;
        _on = on;
        _rule = its.Rule;
        _all = its.All;
        _nullable = its.Nullable;
        Said = this;
    }

    /// <summary>The address of a schema, which a kept value's type is read as: the <paramref name="place"/> it stands at,
    /// and the one it goes <paramref name="by"/> when that is another. It answers those, its <paramref name="name"/>, and a
    /// yes for itself. What the file says is asked of the type it is opened to, never of this.</summary>
    internal @this(file.place.@this place, file.place.@this? by, string? name)
    {
        Place = place;
        By = by;
        Name = name;
        IsAddress = true;
        Said = this;
    }

    /// <summary>The <paramref name="address"/> of what is in the value that <paramref name="holder"/> has: what it is there is
    /// said by <paramref name="part"/> of the type of that one. With no part, it is that of the very value.</summary>
    internal @this(@this address, holder.@this holder, System.Func<global::app.type.@this, global::app.type.@this?>? part = null)
        : this(address.Place!.Value, address.By, address.Name)
    {
        _holder = holder;
        _part = part;
    }

    private readonly holder.@this? _holder;
    private readonly System.Func<global::app.type.@this, global::app.type.@this?>? _part;

    /// <summary>Whether it is only the address of one, whose file may not have been read.</summary>
    internal bool IsAddress { get; }

    /// <summary>Whether it is opened to the type of one value, with the parts that apply to it, and not to what the file says
    /// of any.</summary>
    internal bool IsHeld => _holder != null && _part == null;

    /// <summary>The type at this address, as the file says it; in a value that was kept, with what the parts that apply to
    /// that one say of it too. The first who asks has it opened, and it is kept, so a value in memory has the fields it was
    /// opened with though the file changes. One that can't be opened is the error, and is asked again.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.type.@this> Open(global::app.actor.context.@this context)
        => _opened ??= await Inside(context) ?? await context.App.type.list.schema.At(Place!.Value, context);

    private global::app.type.@this? _opened;

    // What the value it is in says it is; null for one in no other, and for one that is of another type than is said there.
    private async System.Threading.Tasks.ValueTask<global::app.type.@this?> Inside(global::app.actor.context.@this context)
        => _holder == null ? null : _part == null ? await _holder.Type(context)
            : _part(await _holder.Type(context)) is { Schema: { } schema } type && schema.IsSame(this) ? type : null;

    /// <summary>The type of <paramref name="item"/>, which has this schema: its own, or when this is an address, the one the
    /// file says it has, with the fields of the parts that apply to it.</summary>
    internal System.Threading.Tasks.ValueTask<global::app.type.@this> Open(item.@this item, global::app.actor.context.@this context)
        => IsAddress ? new make.@this(context).Open(item) : new(item.Type);

    // What only an opened one has.
    private T Known<T>(T? value) where T : class
        => value ?? throw new System.InvalidOperationException($"the schema at {Place!.Value.File.Path.Raw}#{Place!.Value.Pointer} is asked before it is opened");

    /// <summary>Where a file says it; null for one written where it is used, and for one that only a value's own parts put
    /// together.</summary>
    internal schema.file.place.@this? Place { get; }

    /// <summary>Where the one it goes by the name of stands, when that is another: a field that is a <c>bank</c> of
    /// <c>$defs</c> and has a field more, by a <c>then</c>, stands at the field and goes by bank.</summary>
    internal schema.file.place.@this? By { get; }

    // Where `top` is named, for one that stands at `place`; null when it is there, or has no name.
    private schema.file.place.@this? Named(@this? top, schema.file.place.@this? place)
        => top?.Name != null && (top.By ?? top.Place) is { } by && place?.IsSame(by) != true ? by : null;

    /// <summary>What was written: this very one, or for one value's, with the fields of the parts that applied to it, the one
    /// the value was made by. Two values of one schema have one type, whichever parts applied.</summary>
    internal @this Said { get; }

    /// <summary>What a schema file's name ends with.</summary>
    internal const string Extension = ".schema.json";

    /// <summary>Whether <paramref name="name"/> is written as a schema's file is, not as a type's name. One that ends in
    /// <c>.json</c> alone is too, and its load says how to name it. Asked of every type read, so it makes nothing.</summary>
    internal static bool IsFile(string? name) => name?.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Whether what is written in <paramref name="view"/>, or read as written in it, says a type's schema.</summary>
    internal static bool IsKept(global::app.View view)
        => view.Shows(typeof(global::app.type.@this).GetProperty(nameof(global::app.type.@this.Schema))!, tagged: true);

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

    /// <summary>The file it goes by; null for one that is a place in a file, and for one written where it is used.</summary>
    public item.path.@this? Path => Name != null && (By ?? Place) is { Pointer: "" } place ? place.File.Path : null;

    /// <summary>The name a value of it goes by, its file's (<c>createUser.schema.json</c> is createUser); the whole file
    /// name when the short one is a type of plang's (<c>event.schema.json</c>), whose word stays plang's. One a file has
    /// under <c>$defs</c> goes by its name there, and by none when that is a type of plang's. Null for one written where it
    /// is used.</summary>
    public string? Name { get; }

    /// <summary>Every written schema a value of it is one of, each once: itself, and those it builds on, all the way
    /// (<c>allOf</c>), so an employee that builds on person is a person. They are named, never found by having the same
    /// fields.</summary>
    internal @this[] All => Known(_all);

    private readonly @this[]? _all;

    /// <summary>Whether a value of it is one of <paramref name="word"/>, the name of a schema.</summary>
    internal bool Is(string word)
        => string.Equals(Name, word, System.StringComparison.OrdinalIgnoreCase)
            || System.Array.Exists(All, one => string.Equals(one.Name, word, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether a value of it is one of the schema the file <paramref name="path"/> is.</summary>
    internal bool Is(item.path.@this path) => path.Equals(Path) || System.Array.Exists(All, one => path.Equals(one.Path));

    /// <summary>Whether a value of it is one of <paramref name="schema"/>: of every one that is of, and no null where that
    /// takes none. One value's asks what was written, as <c>as</c> does, so two equal ones answer alike.</summary>
    internal bool Is(@this schema)
        => ReferenceEquals(this, schema) || (IsAddress || schema.IsAddress) && IsSame(schema.Said)
            || (schema.Said.Nullable || !Nullable)
                && System.Array.TrueForAll(schema.Said.All, asked => System.Array.Exists(All, asked.IsSame));

    /// <summary>Whether this and <paramref name="other"/> are one, as two types are: the very same; what one place in a file
    /// says; or two written where they are used that have the same fields. Where schemas are put together they are told apart
    /// by themselves: several may stand at one place, each saying more than the last.</summary>
    internal bool IsSame(@this other)
        => ReferenceEquals(this, other) || (Place, other.Place) switch
        {
            ({ } place, { } its) => place.IsSame(its),
            (null, null) => Rule.SequenceEqual(other.Rule) && Property.Count == other.Property.Count
                && Property.All(field => other.Property[field.Name] is { } its && field.Nullable == its.Nullable && field.Type.Equals(its.Type)),
            _ => false,
        };

    /// <summary>Whether a row of a list, or a value of a dict of one type, may be null, held as a null of its type. A field
    /// that may be says so itself (<c>property.Nullable</c>).</summary>
    internal bool Nullable => Known(_all) != null && _nullable;

    private readonly bool _nullable;

    /// <summary>The fields, each with its type, whether it may be null, and what it is when it wasn't sent. None for the
    /// schema of a value that has no fields.</summary>
    public property.list.@this Property => Known(_property ??= _on?.Stand(Put!.Schema!.Property));

    private property.list.@this? _property;

    /// <summary>Of a field in one value's schema: the type it was put together as, before it was stood where the field
    /// does; null for any other.</summary>
    internal global::app.type.@this? Put { get; }

    // The schema that stands at that field. The fields are found at the first ask, since a type may have itself in it.
    private readonly @this? _on;

    /// <summary>What a file writes of a field and the field can't tell, for a schema that builds on this one: whether it
    /// takes a null (null when it doesn't say), and its default as it was written, and where.</summary>
    internal System.Collections.Generic.Dictionary<string, (bool? Nullable, item.@this? Default, file.place.@this Place)> Written { get; }
        = new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>The field <paramref name="name"/> of a value that doesn't hold it (<c>data.IsUnsent</c>), be it one that only a
    /// <c>then</c> or an <c>else</c> names, whichever applies to the value; null when it is no field.</summary>
    internal global::app.data.@this? Unsent(string name, global::app.actor.context.@this context)
        => Of(name) is { } type ? global::app.data.@this.NotFound(Property[name]?.Name ?? name, type, context) : null;

    /// <summary>The same of <paramref name="item"/>, a value of it: an address is opened to know, and one that can't be is
    /// the error.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this?> Unsent(item.@this item, string name,
        global::app.actor.context.@this context)
    {
        if (!IsAddress) return Unsent(name, context);
        try { return (await Open(item, context)).Schema?.Unsent(name, context); }
        catch (global::app.error.AppException unread) { return context.Error(unread.Error); }
    }

    /// <summary>The type of the field <paramref name="name"/>, with all that is said of it whichever parts apply to the value;
    /// null when it is no field.</summary>
    internal global::app.type.@this? Of(string name)
    {
        System.Collections.Generic.List<global::app.type.@this> each =
            [.. Side().Select(side => side.Field(name)).OfType<property.@this>().Select(field => field.Type)];
        // the field's own may know what the others say already; one that only an `if` asks about says nothing
        if (Property[name]?.Type is { } type)
        {
            if ((!type.Polymorphic || type.Schema != null) && each.TrueForAll(one => Knows(type, one))) return type;
            each.Insert(0, type);
        }
        return each.Count == 0 ? null : Of(each, Place?.Of(name));
    }

    // Whether `type` says all that `other` does of a value that is both, itself or by what may apply to it.
    private bool Knows(global::app.type.@this type, global::app.type.@this other)
        => (other.Element is not { } row || type.Element is { } element && Knows(element, row))
           && (other.Schema is not { } its || type.Schema is { } schema && System.Array.TrueForAll(its.All, one =>
               System.Array.IndexOf(schema.All, one) >= 0 || schema.Side().Exists(side => side.Schema is { } said && System.Array.IndexOf(said.All, one) >= 0)));

    // The type of what stands at `place`, with all that `each` says of it; what each row of it is, likewise.
    private global::app.type.@this Of(System.Collections.Generic.List<global::app.type.@this> each, schema.file.place.@this? place)
    {
        // the one with something in it: a part that only says it is there says nothing of it
        var type = each.Find(one => one.Schema != null) ?? each.Find(one => !one.Polymorphic) ?? each[0];
        var row = each.FindAll(one => one.Name == type.Name).Select(one => one.Element).OfType<global::app.type.@this>().ToList();
        global::app.type.rule.@this[] rule = [.. each.Where(one => one.Schema != null && !ReferenceEquals(one, type)).Distinct()
            .Select(one => new item.rule.side(one))];
        // what several say of it stands here, not where one of them says it
        if (rule.Length == 0 && row.Count < 2) return type;
        var kind = type.kind;
        if (row.Count > 1) kind = type.Family.kind.Coin(Of(row, type.Name == "dict" ? place?.Each : place?.Row));
        return new(type.Family, kind.IsEmpty ? null : kind, false, type.Template)
        {
            Schema = type.Schema is not { } its ? null
                : new(its.Property, [.. rule, .. its.Rule], its.All, its.Nullable, its, place ?? its.Place),
        };
    }

    /// <summary>The fields <paramref name="property"/> of one value of this, with what the parts that applied to it say: each
    /// stands where this says that field does, and goes by the same name, whichever applied.</summary>
    internal property.list.@this Stand(property.list.@this property)
    {
        var fields = new property.list.@this();
        foreach (var field in property)
            fields.Add(Of(field.Name) is not { } said || Stand(field.Type, said) is var type && ReferenceEquals(type, field.Type) ? field
                : new property.@this { Name = field.Name, Type = type, Nullable = field.Nullable, Default = field.Default });
        return fields;
    }

    // `type`, standing where `said` does; and what each row of it is, where each row of that does.
    private global::app.type.@this Stand(global::app.type.@this type, global::app.type.@this said)
    {
        var kind = type.kind;
        if (type.Element is { } element && said.Element is { } row && Stand(element, row) is var each && !ReferenceEquals(each, element))
            kind = type.Family.kind.Coin(each);
        var schema = type.Schema is { } its && said.Schema is { } other && !ReferenceEquals(its, other) ? new @this(type, other) : type.Schema;
        return ReferenceEquals(kind, type.kind) && ReferenceEquals(schema, type.Schema) ? type
            : new(type.Family, kind.IsEmpty ? null : kind, false, type.Template) { Schema = schema };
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
    internal global::app.type.rule.@this[] Rule => Known(_rule);

    private readonly global::app.type.rule.@this[]? _rule;
}
