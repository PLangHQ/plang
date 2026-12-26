namespace app.type.schema.whole;

/// <summary>
/// The schemas one read makes, being made whole. One that builds on others has their rules at once, and their fields once
/// every field is read, since a type may have itself in it. A value that is several at once is of the one schema there is
/// for that set of them, so putting together ends, whatever names what.
/// </summary>
internal sealed class @this(global::app.actor.context.@this context)
{
    // How many sets of schemas one read may put together: each may be combined with each, and no program means that.
    private const int Most = 1000;

    private readonly System.Collections.Generic.List<schema.@this> _made = [];

    // Those whose fields aren't put together yet, and where each is said.
    private readonly System.Collections.Generic.Dictionary<schema.@this, file.place.@this> _apart = [];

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
        file.place.@this place, item.path.@this? path = null, string? name = null)
    {
        var narrower = Narrower(type, rule, part, place);
        var on = All(part);
        var made = new schema.@this(property, Rule(rule.Concat(on.SelectMany(one => one.Rule))), path, name, on);
        _made.Add(made);
        _apart[made] = place;
        _of[property] = made;
        return Typed(narrower, made);
    }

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
        var made = isAsked ? Type(context.App.type.list["item"], property, [], [part], place)
            : Type(type, property, [.. type.Schema?.Rule.Where(rule => rule.Word == "format") ?? []], [part], place);
        _beside[made.Schema!] = (of, isAsked);
        return made;
    }

    // Each rule once, in its turn.
    private global::app.type.rule.@this[] Rule(System.Collections.Generic.IEnumerable<global::app.type.rule.@this> rule)
        => [.. rule.Distinct().OrderBy(one => one.Turn)];

    /// <summary>The type of a value that is a <paramref name="type"/> with the rules <paramref name="rule"/>, and every
    /// <paramref name="part"/> too: the one that says most.</summary>
    internal global::app.type.@this Narrower(global::app.type.@this type, System.Collections.Generic.IReadOnlyList<global::app.type.rule.@this> rule,
        System.Collections.Generic.IReadOnlyList<global::app.type.@this> part, file.place.@this place)
        => Narrower([Typed(type, new(new(), [.. rule])), .. part], place);

    /// <summary>The type of a value that is a <paramref name="type"/> or null.</summary>
    internal global::app.type.@this Nullable(global::app.type.@this type, file.place.@this place)
        => Typed(type, Schema(All([type]), true, place));

    /// <summary>The list, or the dict, that is of <paramref name="element"/>.</summary>
    internal global::app.type.@this Of(global::app.type.@this type, global::app.type.@this element, file.place.@this place)
    {
        try { return new(type.Family, type.Family.kind.Coin(element), false, null); }
        catch (global::app.error.AppException refused) { throw place.Refused(refused.Error.Message); }
    }

    /// <summary>Whether what is sent for it is a text, which its <c>format</c> may make another type.</summary>
    internal bool IsText(global::app.type.@this type)
        => type.Name == "text" || type.Schema?.Rule.Any(rule => rule.Word == "format") == true;

    /// <summary>Every field is read: those of what each schema builds on are put beside its own, and the defaults are
    /// made.</summary>
    internal async System.Threading.Tasks.Task End()
    {
        // putting two fields together may make a schema of both, whose fields are put together in their turn
        for (var i = 0; i < _made.Count; i++) Join(_made[i]);
        var asked = new System.Collections.Generic.HashSet<schema.@this>();
        foreach (var made in _made) await Default(made, asked);
    }

    // A value that is each of these at once.
    private global::app.type.@this Both(System.Collections.Generic.IReadOnlyList<global::app.type.@this> each, file.place.@this place)
    {
        // any value, of which nothing more is said, says nothing here, of a null either
        each = [.. each.Where(type => !type.Polymorphic || type.Schema != null).Distinct(System.Collections.Generic.ReferenceEqualityComparer.Instance)
            .Cast<global::app.type.@this>()];
        return each.Count switch
        {
            0 => context.App.type.list["item"],
            1 => each[0],
            _ => Typed(Narrower(each, place), Schema(All(each), each.All(type => type.Schema?.Nullable == true), place)),
        };
    }

    // Every schema a value of all of `each` is one of, once.
    private schema.@this[] All(System.Collections.Generic.IEnumerable<global::app.type.@this> each)
        => [.. each.SelectMany(type => type.Schema?.All ?? []).Distinct()];

    // The one schema of a value that is of all of these; null when there are none to be of.
    private schema.@this? Schema(schema.@this[] all, bool nullable, file.place.@this place)
    {
        // the one that builds on every other is the set
        var top = System.Array.Find(all, one => one.All.Length == all.Length);
        if (!nullable && (top != null || all.Length == 0)) return top;
        var kept = nullable ? _nullable : _both;
        var set = all.ToHashSet();
        if (kept.TryGetValue(set, out var known)) return known;
        if (top == null && kept.Count >= Most) throw place.Refused($"its schemas combine in too many ways, more than {Most}");
        var made = new schema.@this(new(), Rule(all.SelectMany(one => one.Rule)), all, nullable, top);
        kept[set] = made;
        _made.Add(made);
        _apart[made] = place;
        return made;
    }

    private global::app.type.@this Typed(global::app.type.@this type, schema.@this? schema)
        => new(type.Family, type.kind.IsEmpty ? null : type.kind, false, null) { Schema = schema };

    // Of the types a value has at once, the one that says most, what each is of put together.
    private global::app.type.@this Narrower(System.Collections.Generic.IReadOnlyList<global::app.type.@this> each, file.place.@this place)
    {
        var type = each.Aggregate((one, other) => Narrower(one, other, place));
        var element = each.Select(Element).OfType<global::app.type.@this>().ToList();
        if (element.Count == 0) return type;
        var inside = type.Name == "dict" ? place.Of("*") : place.Row;
        return Of(type, Both(element, inside), inside);
    }

    private global::app.type.@this Narrower(global::app.type.@this one, global::app.type.@this other, file.place.@this place)
        => Common(one, other) ?? throw place.Refused($"no value is both {one.Face} and {other.Face}");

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
    // when one says so and none says it may not; its default is the nearest, made for what it is here.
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
                written = (Nullable(named.Select(one => one.Written.Nullable)),
                    named.Select(one => one.Written.Default).FirstOrDefault(value => value != null), place.Of(nearest.Name));
                nearest = new property.@this
                {
                    Name = nearest.Name, Type = Both([.. named.Select(one => one.Field.Type)], written.Place), Nullable = written.Nullable == true,
                };
            }
            schema.Property.Set(nearest);
            schema.Written[nearest.Name] = written;
        }
        if (_beside.TryGetValue(schema, out var beside)) Join(schema, _of[beside.Of], beside.IsAsked, place);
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
                schema.Property.Set(new property.@this { Name = field.Name, Type = context.App.type.list["item"], Nullable = field.Nullable });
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
    private async System.Threading.Tasks.Task<item.@this> Made(property.@this field, global::app.data.@this written, file.place.@this place)
    {
        if (written.Peek().IsNull && field.Nullable) return new item.@null.@this(field.Type);
        var make = new make.@this(context);
        var made = await make.Start(field.Type, written);
        return made != null && make.Problem.Count == 0 ? made
            : throw place.Refused($"`default` doesn't fit its own field: {make.Problem}");
    }
}
