namespace app.type.schema.whole;

/// <summary>
/// Schemas being put together: those one read makes, or those that apply to the values of one check. One that builds on
/// others has their rules at once, and their fields once every field is read, since a type may have itself in it. A value
/// that is several at once is of the one type there is for that set of them, so putting together ends, whatever names what.
/// What it makes is of <paramref name="types"/>, and of no app that asks.
/// </summary>
internal sealed class @this(global::app.type.list.@this types, global::app.actor.context.@this context)
{
    // How many sets of schemas one read, or one value, may put together: each may be combined with each, and no program
    // means that.
    private const int Most = 1000;

    // How many this one read, or this one value, has put together.
    private int _count;

    private readonly System.Collections.Generic.List<schema.@this> _made = [];

    // How many of those have their fields.
    private int _joined;

    // Those whose fields aren't put together yet, and where each is said; null for what no file says, only a value is.
    private readonly System.Collections.Generic.Dictionary<schema.@this, file.place.@this?> _apart = [];

    // The schema of each set, and of each whose value may be null too.
    private readonly System.Collections.Generic.Dictionary<System.Collections.Generic.HashSet<schema.@this>, schema.@this> _both =
        new(System.Collections.Generic.HashSet<schema.@this>.CreateSetComparer());
    private readonly System.Collections.Generic.Dictionary<System.Collections.Generic.HashSet<schema.@this>, schema.@this> _nullable =
        new(System.Collections.Generic.HashSet<schema.@this>.CreateSetComparer());

    /// <summary>The type a file or a place in one says: a <paramref name="type"/> with the fields
    /// <paramref name="property"/>, which may be added later, and the rules <paramref name="rule"/>, that is every
    /// <paramref name="part"/> too.</summary>
    internal global::app.type.@this Type(global::app.type.@this type, property.list.@this property,
        System.Collections.Generic.IReadOnlyList<global::app.type.rule.@this> rule, System.Collections.Generic.IReadOnlyList<global::app.type.@this> part,
        file.place.@this place, string? name = null)
    {
        var narrower = Narrower(type, rule, part, place);
        var on = All(part);
        var made = new written.@this(property, Rule(rule.Concat(on.SelectMany(one => one.Rule))), name, on, place: place);
        _made.Add(made);
        _here.Add(made);
        _apart[made] = place;
        _of[property] = made;
        return Kept(Typed(narrower, made));
    }

    // The schemas made here. Any other was finished by the read that made it, and every value of its file shares it: nothing
    // is written in one.
    private readonly System.Collections.Generic.HashSet<schema.@this> _here = [];

    // `type`, that a file says or that was put together.
    private global::app.type.@this Kept(global::app.type.@this type)
    {
        if (type.Schema != null && _here.Contains(type.Schema)) _typed.Add(type);
        return type;
    }

    /// <summary>What a schema knows of others: the <paramref name="Type"/> it was before it knew any, those that say more of
    /// a value beside it (<paramref name="Side"/>), and those that ask inside it (<paramref name="Asks"/>). Each is what it
    /// was alone, so there is one schema for each set of them, and the sets end.</summary>
    internal sealed record Known(global::app.type.@this Type, global::app.type.@this[] Side, global::app.type.@this[] Asks);

    private Known Knows(global::app.type.@this type) => type.Schema?.Known ?? new(type, [], []);

    // The schema that knows each of these, by its key.
    private readonly System.Collections.Generic.Dictionary<string, schema.@this> _schema = [];

    // What the schema that knows `known` is found by.
    private string Key(Known known)
    {
        return $"{Numbered(known.Type)} beside {Each(known.Side)} asked {Each(known.Asks)}";

        string Each(global::app.type.@this[] each) => string.Join(' ', each.Select(Numbered).Order());
        // two types of one schema say the same, whatever their name and kind
        int Numbered(global::app.type.@this type) => Number((object?)type.Schema ?? type);
    }

    // `known` with those of `more` that say what `schema` doesn't: one it is says nothing new.
    private global::app.type.@this[] With(global::app.type.@this[] known, System.Collections.Generic.IEnumerable<global::app.type.@this> more, schema.@this schema)
        => [.. known.Concat(more.Where(one => one.Schema is { } said && !System.Array.TrueForAll(said.All, schema.All.Contains)))
            .DistinctBy(one => one.Schema)];

    // The schema that has each list of fields.
    private readonly System.Collections.Generic.Dictionary<property.list.@this, schema.@this> _of = [];

    // Of the schemas that are asked of a value beside its own: the fields its own has, and whether it is only asked.
    private readonly System.Collections.Generic.Dictionary<schema.@this, (property.list.@this Of, bool IsAsked)> _beside = [];

    /// <summary>The type that a value of <paramref name="type"/>, with the fields <paramref name="of"/>, is besides when
    /// <paramref name="part"/> applies to it (<c>anyOf</c>, <c>then</c>); or is asked whether it fits, when
    /// <paramref name="isAsked"/> (<c>if</c>, <c>not</c>), which may ask for what the value can't be. Its fields go in
    /// <paramref name="property"/>.</summary>
    internal global::app.type.@this Beside(global::app.type.@this type, global::app.type.@this part, property.list.@this property,
        property.list.@this of, bool isAsked, file.place.@this place)
    {
        // what the value is made of is the type's own to say (an image is made of its bytes)
        var made = isAsked ? Type(types["item"], property, [], [part], place)
            : Type(type, property, [.. type.Schema?.Rule.Where(rule => rule.Reads) ?? []], [part], place);
        _beside[made.Schema!] = (of, isAsked);
        return made;
    }

    /// <summary>A part that applies to a value: the type it says, whether that is what the value is, and the parts of it that
    /// apply too.</summary>
    internal sealed record Part(global::app.type.@this Type, bool Names, System.Collections.Generic.IReadOnlyList<Part> Each);

    // The type of each value that was put together.
    private readonly System.Collections.Generic.Dictionary<string, global::app.type.@this> _whole = [];

    /// <summary>The one type of a value of <paramref name="type"/> that every one of <paramref name="part"/> applies
    /// to.</summary>
    internal global::app.type.@this Of(global::app.type.@this type, System.Collections.Generic.IReadOnlyList<Part> part)
    {
        // of no type and no name, a value is what it fits, and that is all it is
        if (part is [{ Names: true } only] && type is { Polymorphic: true, Schema: { Name: null, IsChoice: true } })
            return only.Each.Count == 0 ? only.Type : Of(only.Type, only.Each);

        // one that is a field of another value is put together with these from what that was itself
        System.Collections.Generic.List<global::app.type.@this> each = [type.Schema?.Unplaced(type) ?? type];
        Add(part);
        // two values of the same parts may differ in which of them they are
        var key = $"{Key(each)} is {Is(part)}";
        if (_whole.TryGetValue(key, out var known)) return known;

        _count = 0;
        var both = Both(each, null);
        Join();
        var all = type.Schema!.All.AsEnumerable();
        Name(part);
        // its fields may be the file's own: what is asked about is put in a list of this value's
        var fields = new property.list.@this();
        foreach (var field in both.Schema!.Property) fields.Add(field);
        var whole = _whole[key] =Typed(both, new value.@this(Said(type, part), fields, both.Schema.Rule, [.. all.Distinct()]));
        _here.Add(whole.Schema!);
        Side();
        Side(whole.Schema!);
        Finish();
        Ask(whole);
        Finish();
        foreach (var field in whole.Schema!.Said.Stand(whole.Schema.Property)) whole.Schema.Property.Set(field);
        return whole;

        void Add(System.Collections.Generic.IReadOnlyList<Part> part)
        {
            foreach (var one in part)
            {
                each.Add(one.Type);
                Add(one.Each);
            }
        }

        // the parts the value is, in their order, each with those it is besides
        string Is(System.Collections.Generic.IReadOnlyList<Part> part)
            => string.Join(' ', part.Where(one => one.Names).Select(one => $"{Alike(one.Type)}({Is(one.Each)})"));

        void Name(System.Collections.Generic.IReadOnlyList<Part> part)
        {
            foreach (var one in part.Where(one => one.Names))
            {
                all = all.Concat(one.Type.Schema?.All ?? []);
                Name(one.Each);
            }
        }
    }

    // What a field says itself, of the type it is with what the parts that apply to its dict say of it too.
    private global::app.type.@this Itself(global::app.type.@this type)
    {
        type = Knows(type.Schema?.Unplaced(type) ?? type).Type;
        return _from.GetValueOrDefault(type)?[0] ?? type;
    }

    // The schema that a value of `type` goes by: that type's, but when its field says nothing besides which it may be, the
    // one the value is.
    private schema.@this Said(global::app.type.@this type, System.Collections.Generic.IReadOnlyList<Part> part)
    {
        var said = type.Schema!;
        if (!type.kind.IsEmpty || Itself(type).Schema?.IsChoice != true || part.FirstOrDefault(one => one.Names) is not { Type.Schema: not null } named) return said;
        var its = Said(named.Type, named.Each);
        return its.Name != null || said.Name == null ? its : said;
    }

    // Each rule once, in its turn.
    private global::app.type.rule.@this[] Rule(System.Collections.Generic.IEnumerable<global::app.type.rule.@this> rule)
        => [.. rule.Distinct().OrderBy(one => one.Turn)];

    /// <summary>The type of a value that is a <paramref name="type"/> with the rules <paramref name="rule"/>, and every
    /// <paramref name="part"/> too: the one that says most.</summary>
    internal global::app.type.@this Narrower(global::app.type.@this type, System.Collections.Generic.IReadOnlyList<global::app.type.rule.@this> rule,
        System.Collections.Generic.IReadOnlyList<global::app.type.@this> part, file.place.@this place)
        => Narrower([Typed(type, new written.@this(new(), [.. rule])), .. part], place);

    /// <summary>The type of a value that is a <paramref name="type"/> or null.</summary>
    internal global::app.type.@this Nullable(global::app.type.@this type, file.place.@this place)
        => Kept(Typed(type, Schema(All([type]), true, place)));

    /// <summary>The list, or the dict, that is of <paramref name="element"/>.</summary>
    internal global::app.type.@this Of(global::app.type.@this type, global::app.type.@this element, file.place.@this? place)
    {
        try { return new(type.Family, type.Family.kind.Coin(element), false, null); }
        catch (global::app.error.AppException refused) { throw Refused(place, refused.Error.Message); }
    }

    // What can't be put together: said at its place in the file, when a file says it.
    private System.Exception Refused(file.place.@this? place, string why)
        => place?.Refused(why) ?? new global::app.error.AppException(new global::app.error.@this(why, "SchemaInvalid", 400));

    /// <summary>Whether what is sent for it is a text, which its <c>format</c> may make another type.</summary>
    internal bool IsText(global::app.type.@this type)
        => type.Name == "text" || type.Schema?.Rule.Any(rule => rule.Reads) == true;

    /// <summary>Every field is read: those of what each schema builds on are put beside its own, and the defaults are
    /// made.</summary>
    internal async System.Threading.Tasks.Task End()
    {
        Join();
        Side();
        var asked = new System.Collections.Generic.HashSet<schema.@this>();
        foreach (var made in _made) await Default(made, asked);
        Finish();
    }

    // Has each one made here know what others say of it, and have what is asked inside it: either may make more. After this
    // none of them changes.
    private void Finish()
    {
        while (_sided < _typed.Count || _asked < _typed.Count)
        {
            Side();
            Ask();
        }
    }

    // The types made here, a file's and those put together, each with its schema.
    private readonly System.Collections.Generic.List<global::app.type.@this> _typed = [];

    // How many of those have in their fields what a part that may not apply says of them.
    private int _sided;

    private void Side()
    {
        for (; _sided < _typed.Count; _sided++)
            if (_typed[_sided].Schema is { } schema) Side(schema);
    }

    // Has what each field of `schema` holds know what a `then` or an `else` says of it too: a value in that field may be
    // read alone, away from the dict that says it.
    private void Side(schema.@this schema)
    {
        if (schema.Side() is not { Count: > 0 } side) return;
        foreach (var field in schema.Property.ToList())
        {
            // it is a field of this one, whichever of its parts says it: that part knows nothing of this one's `then`
            var type = Sided(field.Type, side.Select(one => one.Field(field.Name)?.Type).OfType<global::app.type.@this>(), schema.Place?.Of(field.Name));
            if (ReferenceEquals(type, field.Type)) continue;
            schema.Property.Set(new property.@this { Name = field.Name, Type = type, Nullable = field.Nullable, Default = field.Default });
        }
    }

    // `type`, what a field or a row is, knowing what each of `side` says of it.
    private global::app.type.@this Sided(global::app.type.@this type, System.Collections.Generic.IEnumerable<global::app.type.@this> side,
        file.place.@this? place)
    {
        if (Element(type) is { } element)
            return Sided(element, side.Select(Element).OfType<global::app.type.@this>(), place?.Row) is var row && ReferenceEquals(row, element) ? type
                : Typed(Of(type, row, null), type.Schema);
        if (type.Name != "dict") return type;
        var known = Knows(type);
        var schema = type.Schema ?? new written.@this(new(), []);
        // of one that knows others only what it says itself, which may be nothing
        var all = With(known.Side, side.Select(one => Knows(one).Type), schema);
        if (all.Length == known.Side.Length) return type;
        var knows = known with { Side = all };
        var key = Key(knows);
        if (_schema.TryGetValue(key, out var made)) return Typed(type, made);
        Count(place);
        made = _schema[key] = Copy(schema, schema.Rule.Concat(all.Skip(known.Side.Length).Select(one => new item.rule.side(one))),
            place ?? schema.Place, known.Type.Schema ?? schema, knows);
        return Kept(Typed(type, made));
    }

    // What `schema` says, with the rules `rule`, knowing `known`: it is made here, so its fields may still change.
    private schema.@this Copy(schema.@this schema, System.Collections.Generic.IEnumerable<global::app.type.rule.@this> rule,
        file.place.@this? place, schema.@this top, Known known)
    {
        var made = new written.@this(schema, Rule(rule), known, place, top);
        _here.Add(made);
        return made;
    }

    // How many of those were asked what their rules only ask about.
    private int _asked;

    private void Ask()
    {
        for (; _asked < _typed.Count; _asked++) Ask(_typed[_asked]);
    }

    // Those whose fields have what their rules only ask about among them.
    private readonly System.Collections.Generic.HashSet<schema.@this> _asks = [];

    // Puts among the fields of a value of `type` what only a rule that asks (`if`, `not`) names: left out, the rule would
    // answer differently of the value that was made. A value with no fields of its own keeps every name as it is.
    private void Ask(global::app.type.@this type)
    {
        if (!HasFields(type) || !_here.Contains(type.Schema!) || !_asks.Add(type.Schema!)) return;
        foreach (var rule in type.Schema!.Rule)
            if (rule.Asks is { } asks)
                foreach (var each in Asking(asks)) Ask(type.Schema, each);
    }

    // `asks`, and every type its answer turns on: those its rules ask about or may have apply, and theirs, each once.
    // Found once for each: the rules of a schema never change.
    private System.Collections.Generic.List<global::app.type.@this> Asking(global::app.type.@this asks)
    {
        if (_asking.TryGetValue(asks, out var asking)) return asking;
        asking = _asking[asks] = [asks];
        for (var at = 0; at < asking.Count; at++)
            foreach (var type in asking[at].Schema?.Every() ?? [])
                if (!asking.Exists(one => ReferenceEquals(one.Schema, type.Schema))) asking.Add(type);
        return asking;
    }

    private readonly System.Collections.Generic.Dictionary<global::app.type.@this, System.Collections.Generic.List<global::app.type.@this>> _asking =
        new(System.Collections.Generic.ReferenceEqualityComparer.Instance);

    // Whether a value of `type` has the fields its schema says and no other: one of one type takes any name.
    private bool HasFields(global::app.type.@this type)
        => type.Schema is { Property.Count: > 0 } && Element(type) == null;

    // Whether a value of `type`, which has no fields, may have some by a part of it.
    private bool MayHaveFields(global::app.type.@this type)
        => type.Schema is { Property.Count: 0 } schema && Element(type) == null && schema.Parts().Exists(HasFields);

    // Puts the fields that only `asks` names in `schema`: they are as they were sent. One that may have no other gets none,
    // and only what is asked inside those it has.
    private void Ask(schema.@this schema, global::app.type.@this asks)
    {
        foreach (var field in asks.Schema?.Property.ToList() ?? [])
        {
            var named = schema.Property[field.Name];
            if (named == null && schema.IsClosed) continue;
            var type = named == null ? types["item"] : Asked(named.Type, field.Type);
            if (named != null && ReferenceEquals(type, named.Type)) continue;
            schema.Property.Set(new property.@this { Name = field.Name, Type = type, Nullable = named?.Nullable ?? true, Default = named?.Default });
            if (named == null) schema.Written[field.Name] = default;
        }
    }

    // `type`, what a field or a row is, with the fields that only `asks` names. It goes by its own name.
    private global::app.type.@this Asked(global::app.type.@this type, global::app.type.@this asks)
    {
        if (Element(type) is { } element && Element(asks) is { } row)
            return Asked(element, row) is var inside && ReferenceEquals(inside, element) ? type : Typed(Of(type, inside, null), type.Schema);
        if (asks.Schema == null || type.Schema is not { } schema) return type;
        var hasFields = HasFields(type);
        if (!hasFields && !MayHaveFields(type)) return type;
        Ask(type);
        var known = Knows(type);
        // one that others ask inside of asks what they do too
        var its = Knows(asks);
        var all = With(known.Asks, its.Asks.Prepend(its.Type).SelectMany(Asking).Select(one => Knows(one).Type), schema);
        if (all.Length == known.Asks.Length) return type;
        var knows = known with { Asks = all };
        var key = Key(knows);
        if (_schema.TryGetValue(key, out var one)) return ReferenceEquals(one, schema) ? type : Typed(type, one);
        Count(schema.Place);
        var more = all.Skip(known.Asks.Length);
        // with no fields it has those of whichever of its parts applies: the names are put among those then
        var made = Copy(schema, hasFields ? schema.Rule : schema.Rule.Concat(more.Select(each => new item.rule.asked(each))), schema.Place, schema, knows);
        // kept before its fields are, since a type may have itself in it
        _schema[key] = made;
        if (!hasFields) return Kept(Typed(type, made));
        foreach (var each in more) Ask(made, each);
        // one that already has all they name is as it was
        if (made.Property.Count > schema.Property.Count || made.Property.Any(field => !ReferenceEquals(field, schema.Property[field.Name])))
            return Kept(Typed(type, made));
        _schema[key] = schema;
        return type;
    }

    // Putting two fields together may make a schema of both, whose fields are put together in their turn.
    private void Join()
    {
        for (; _joined < _made.Count; _joined++) Join(_made[_joined]);
    }

    // The types each was put together from; the number each type goes by, and what each set of them is.
    private readonly System.Collections.Generic.Dictionary<global::app.type.@this, global::app.type.@this[]> _from =
        new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
    private readonly System.Collections.Generic.Dictionary<object, int> _number =
        new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
    private readonly System.Collections.Generic.Dictionary<string, global::app.type.@this> _type = [];

    // What a set of types is found by, whatever their order.
    private string Key(System.Collections.Generic.IEnumerable<global::app.type.@this> each)
        => string.Join(' ', each.Select(Alike).Distinct().Order());

    // The number of each type that has a schema: a field that stands somewhere has a type of its own, and two types of one
    // schema, one name and one kind say the same. A list's kind, or a dict's, is what it is of.
    private readonly System.Collections.Generic.Dictionary<(schema.@this Schema, string Name, string Kind, int Element), int> _alike = [];

    // The number `type` has with every type alike.
    private int Alike(global::app.type.@this type)
    {
        if (type.Schema is not { } schema) return Number(type);
        var alike = (schema, type.Name, type.kind.IsEmpty ? "" : type.kind.Name, Element(type) is { } element ? Alike(element) : -1);
        return _alike.TryGetValue(alike, out var number) ? number : _alike[alike] = Number(type);
    }

    private int Number(object one) => _number.TryGetValue(one, out var number) ? number : _number[one] = _number.Count;

    // A value that is each of these at once.
    private global::app.type.@this Both(System.Collections.Generic.IEnumerable<global::app.type.@this> each, file.place.@this? place)
    {
        // any value, of which nothing more is said, says nothing here, of a null either
        global::app.type.@this[] from = [.. each.Where(type => !type.Polymorphic || type.Schema != null)
            .SelectMany(type => _from.GetValueOrDefault(type) ?? [type]).DistinctBy(Alike)];
        if (from.Length == 0) return types["item"];
        if (from.Length == 1) return from[0];
        var key = Key(from);
        if (_type.TryGetValue(key, out var known)) return known;
        var type = _type[key] =Never(from, place) ?? Made();
        if (!from.Contains(type, System.Collections.Generic.ReferenceEqualityComparer.Instance)) _from[type] = from;
        return type;

        global::app.type.@this Made()
        {
            var narrower = Narrower(from, place);
            var schema = Schema(All(from), System.Array.TrueForAll(from, type => type.Schema?.Nullable == true), place);
            // one that says all that the others do is the type
            return System.Array.Find(from, type => ReferenceEquals(type.Schema, schema) && type.Name == narrower.Name
                       && (ReferenceEquals(type.kind, narrower.kind) || Element(narrower) == null && type.kind.Name == narrower.kind.Name))
                   ?? Kept(Typed(narrower, schema));
        }
    }

    // What a value that parts say is two types, and no value is both, is: whatever was sent breaks its one rule. In a file
    // that is an error in the file; null there, and when they are one.
    private global::app.type.@this? Never(global::app.type.@this[] each, file.place.@this? place)
    {
        if (place != null) return null;
        var type = each[0];
        foreach (var other in each)
        {
            if (Common(type, other) is not { } common) return Typed(types["item"], new written.@this(new(), [new item.rule.both(type, other)]));
            type = common;
        }
        return null;
    }

    // Every schema a value of all of `each` is one of, once.
    private schema.@this[] All(System.Collections.Generic.IEnumerable<global::app.type.@this> each)
        => [.. each.SelectMany(type => type.Schema?.All ?? []).Distinct()];

    // The one schema of a value that is of all of these; null when there are none to be of.
    private schema.@this? Schema(schema.@this[] all, bool nullable, file.place.@this? place)
    {
        // the one that builds on every other is the set
        var top = System.Array.Find(all, one => one.All.Length == all.Length);
        if (!nullable && (top != null || all.Length == 0)) return top;
        var kept = nullable ? _nullable : _both;
        var set = all.ToHashSet();
        if (kept.TryGetValue(set, out var known)) return known;
        if (top == null) Count(place);
        // one that only a value is stands where the first of them does, and goes by its name: what its own dict says of it
        if (place == null) top ??= all.FirstOrDefault();
        var made = new written.@this(new(), Rule(all.SelectMany(one => one.Rule)), all, nullable, top, place ?? top?.Place);
        kept[set] = made;
        _made.Add(made);
        _here.Add(made);
        _apart[made] = place;
        return made;
    }

    // One more is put together, for what `place` says.
    private void Count(file.place.@this? place)
    {
        if (++_count > Most) throw Refused(place, $"its schemas combine in too many ways, more than {Most}");
    }

    private global::app.type.@this Typed(global::app.type.@this type, schema.@this? schema)
        => new(type.Family, type.kind.IsEmpty ? null : type.kind, false, null) { Schema = schema };

    // Of the types a value has at once, the one that says most, what each is of put together.
    private global::app.type.@this Narrower(System.Collections.Generic.IReadOnlyList<global::app.type.@this> each, file.place.@this? place)
    {
        var type = each.Aggregate((one, other) => Common(one, other) ?? throw Refused(place, $"no value is both {one.Face} and {other.Face}"));
        var element = each.Select(Element).OfType<global::app.type.@this>().ToList();
        if (element.Count == 0) return type;
        var inside = type.Name == "dict" ? place?.Each : place?.Row;
        return Of(type, Both(element, inside), inside);
    }

    // Of two types, the one that says more; null when no value is both.
    private global::app.type.@this? Common(global::app.type.@this one, global::app.type.@this other)
    {
        if (one.Polymorphic) return other;
        if (other.Polymorphic) return one;
        // what is sent as a text may be another type by its format
        if (IsText(one) && IsText(other))
        {
            if (one.Name == "text" && one.kind.IsEmpty) return other;
            if (other.Name == "text" && other.kind.IsEmpty) return one;
        }
        if (one.Name == other.Name)
        {
            if (one.kind.IsEmpty) return other;
            // what each is of is put together beside this
            if (other.kind.IsEmpty || one.kind.Name == other.kind.Name || Element(one) != null) return one;
        }
        return null;
    }

    // What a list or a dict of one type is of; null for any other type.
    private global::app.type.@this? Element(global::app.type.@this type)
        => (type.kind as item.list.kind.element.@this)?.Element ?? (type.kind as item.dict.kind.element.@this)?.Element;

    // Puts the fields of what `schema` is made of beside its own: one that several have is all of theirs, and may be null
    // when one says so and none says it may not; its default is the nearest. A file's is made for what the field is here; one
    // put together for a value has it made already, and it is asked as what is sent is.
    private void Join(schema.@this schema)
    {
        if (!_apart.Remove(schema, out var place)) return;
        foreach (var one in schema.All) Join(one);
        var fields = schema.All.Prepend(schema).Distinct().SelectMany(one => one.Property.Select(field => (Field: field, Written: one.Written[field.Name])))
            .GroupBy(one => one.Field.Name, System.StringComparer.OrdinalIgnoreCase).Select(named => named.DistinctBy(one => one.Field).ToList()).ToList();
        foreach (var named in fields)
        {
            var (nearest, written) = named[0];
            if (named.Count > 1)
            {
                var at = place?.Of(nearest.Name);
                written = (Nullable(named.Select(one => one.Written.Nullable)),
                    named.Select(one => one.Written.Default).FirstOrDefault(value => value != null), at ?? written.Place);
                nearest = new property.@this
                {
                    Name = nearest.Name, Type = Both(named.Select(one => one.Field.Type), at), Nullable = written.Nullable == true,
                    Default = place != null ? null : named.Select(one => one.Field.Default).FirstOrDefault(value => value != null),
                };
            }
            schema.Property.Set(nearest);
            schema.Written[nearest.Name] = written;
        }
        if (place is { } said && _beside.TryGetValue(schema, out var beside)) Join(schema, _of[beside.Of], beside.IsAsked, said);
    }

    // Puts the fields of `of`, a value's own schema, in `schema`, which is asked of the value beside it. One that only the
    // value's own says is there or not, and what it must be is asked there; one that both say is both. The defaults are
    // filled before this is asked, so none comes along.
    private void Join(schema.@this schema, schema.@this of, bool isAsked, file.place.@this place)
    {
        Join(of);
        foreach (var field in of.Property)
        {
            var written = of.Written[field.Name];
            if (schema.Property[field.Name] is not { } named)
            {
                schema.Property.Set(new property.@this { Name = field.Name, Type = types["item"], Nullable = field.Nullable });
                schema.Written[field.Name] = (written.Nullable, null, written.Place);
                continue;
            }
            var its = schema.Written[named.Name];
            var nullable = Nullable([its.Nullable, written.Nullable]);
            // what is only asked may ask for what the value never is
            var type = isAsked && Common(named.Type, field.Type) == null ? named.Type : Both([named.Type, field.Type], place.Of(named.Name));
            schema.Property.Set(new property.@this { Name = named.Name, Type = type, Nullable = nullable == true });
            schema.Written[named.Name] = (nullable, its.Default, its.Place);
        }
    }

    // Whether a null is taken by all of these: when one says so and none says not; null when none says.
    private bool? Nullable(System.Collections.Generic.IEnumerable<bool?> each)
        => each.Aggregate((bool?)null, (all, one) => all == null ? one : all & (one ?? true));

    // Makes the defaults of the fields `schema` has. Those inside a field come first: a default that is a dict is filled
    // from them.
    private async System.Threading.Tasks.Task Default(schema.@this schema, System.Collections.Generic.HashSet<schema.@this> asked)
    {
        if (!asked.Add(schema)) return;
        foreach (var field in schema.Property.ToList())
        {
            for (var type = field.Type; type != null; type = Element(type))
                if (type.Schema != null) await Default(type.Schema, asked);
            // one with its default was made before
            if (field.Default != null || !schema.Written.TryGetValue(field.Name, out var written) || written.Default == null) continue;
            schema.Property.Set(new property.@this
            {
                Name = field.Name, Type = field.Type, Nullable = field.Nullable, Default = await Made(field, written.Default, written.Place),
            });
        }
    }

    // What `field` is when it wasn't sent, made by the field's own type and asked its rules.
    private async System.Threading.Tasks.Task<item.@this> Made(property.@this field, item.@this written, file.place.@this place)
    {
        if (written.IsNull && field.Nullable) return new item.@null.@this(field.Type);
        var make = new make.@this(context);
        var made = await make.Start(field.Type, written);
        return made != null && make.Problem.Count == 0 ? made
            : throw place.Refused($"`default` doesn't fit its own field: {make.Problem}");
    }
}
