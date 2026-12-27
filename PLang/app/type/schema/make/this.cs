namespace app.type.schema.make;

/// <summary>
/// One value being made a type that says what is in it: a walk over the value, each field and row read as it is made.
/// What doesn't fit is told in the one list the walk holds, and the walk goes on, so a program hears of all of it at
/// once. A value that can't be read is no value that doesn't fit: the read's own error ends the walk. A value made by the
/// type before is walked like any other: a field may have been set since.
/// </summary>
internal sealed class @this(global::app.actor.context.@this context)
{
    /// <summary>What didn't fit. Made at the first ask, so a walk that has nothing to ask costs nothing for it.</summary>
    internal global::app.error.validation.list.@this Problem => _problem ??= new();
    private global::app.error.validation.list.@this? _problem;

    // Where the walk stands, from the root: a field's name, or a row's number. Written out only when a problem is told.
    private readonly System.Collections.Generic.List<(string? Name, int At)> _place = [];

    // What an error that stops the check says the value isn't: what is written into, else the first type asked.
    private global::app.type.@this? _type;

    /// <summary>Who asks: what a rule reads the values with.</summary>
    internal global::app.actor.context.@this Context => context;

    /// <summary><paramref name="value"/> made a <paramref name="type"/>, or why it is none: all that doesn't fit in one
    /// error, or the error of a read.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Create(global::app.type.@this type, global::app.data.@this value)
    {
        try
        {
            var made = await Start(type, value);
            return made == null || Problem.Count > 0 ? Refused(type) : new(value.Name, made, context: context);
        }
        catch (global::app.error.AppException unread) { return context.Error(unread.Error); }
    }

    /// <summary><paramref name="value"/> made a <paramref name="type"/>; null when it doesn't fit, said in
    /// <see cref="Problem"/>.</summary>
    internal async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, global::app.data.@this value)
        => await Start(type, await Read(value));

    /// <summary><paramref name="item"/> made a <paramref name="type"/>, then asked each rule that has.</summary>
    internal async System.Threading.Tasks.ValueTask<item.@this?> Start(global::app.type.@this type, item.@this item)
    {
        if (_place.Count == 0 && _root == null) type = await context.App.type.list.schema.Open(type, context);
        (_root ?? this)._type ??= type;
        item = Sent(type, item);
        if (item.IsNull && type.Schema?.Nullable == true) return new item.@null.@this(type);
        // the type of another value has the fields of the parts that applied to that one: this one is made by what was written
        if (type.Schema is { } its && !ReferenceEquals(its, its.Said)) type = Typed(type, its.Said);
        if (type.Schema != null && System.Array.Exists(type.Schema.Rule, rule => rule.Turn == 1)) return await Whole(type, item);
        var made = await Made(type, item);
        if (made == null || type.Schema == null) return made;
        foreach (var rule in type.Schema.Rule) rule.Check(item, made, this);
        return made;
    }

    /// <summary>The type of <paramref name="item"/>, a value that was made before, with each address in it opened: it has
    /// the fields of the parts that apply to it, as when it was made.</summary>
    internal System.Threading.Tasks.ValueTask<global::app.type.@this> Open(item.@this item)
        => item.Type.Schema is { IsAddress: true } address ? address.Open(item, this) : context.App.type.list.schema.Open(item.Type, context);

    /// <summary>The type of <paramref name="item"/>, a value the file says is a <paramref name="said"/>, with the fields of the
    /// parts that apply to it.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.type.@this> Settled(item.@this item, global::app.type.@this said)
    {
        var type = item.Type;
        var whole = Of(said, (await Settle(said, Opened(item), [], isMade: true)).Part);
        // the file may say of any value; this one is what it was made
        return whole.Element != null && whole.Name == type.Name ? whole : Typed(type, whole.Schema);
    }

    /// <summary>The value a kept <paramref name="slice"/> is. Only a schema has parts that say more of what is in a value than
    /// the file says there, so in one that has its own, each value that says only where its type stands is born knowing that
    /// it is in this one. No file is opened.</summary>
    internal item.@this Kept(item.wire.@this slice)
    {
        var type = slice.Type;
        if (type.Schema is not { IsAddress: true } address) return Read(slice, type);
        // the value asks the same one, so which parts apply to it is settled once, whoever asks
        var value = new address.value.@this(address, slice);
        type = Typed(Told(type, value), value);
        var item = Read(slice, type);
        if (item is not item.dict.@this dict || !dict.KeyNames.Any(IsTold)) return item;

        var entries = new System.Collections.Generic.Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var key in dict.KeyNames)
            entries[key] = IsTold(key) ? As((global::app.data.@this)dict.Stored(key)!, its => Told(its, value, key)) : dict.Stored(key);
        return new item.dict.@this(entries, type);

        // the entries of a dict of one type were born so, with its type
        bool IsTold(string key) => type.Element == null && dict.Stored(key) is global::app.data.@this data && HasAddress(data.Peek().Type);
    }

    // The value `slice` is, read as a `type`.
    private item.@this Read(item.wire.@this slice, global::app.type.@this type)
        => context.App.type.list.Plang.Read((item.wire.@this)slice.Retype(type), slice.View, context).Retype(type);

    private bool HasAddress(global::app.type.@this type)
        => type.Schema is { IsAddress: true } || type.Element is { } element && HasAddress(element);

    // `slot` holding what it does as the type that `told` makes of its own.
    private global::app.data.@this As(global::app.data.@this slot, System.Func<global::app.type.@this, global::app.type.@this> told)
    {
        var data = slot.Copy();
        data.SetValue(slot.Peek().Retype(told(slot.Peek().Type)));
        return data;
    }

    // `type`, of the field `name` of the value `value` is of (of the value itself with no name) or a row in it, `depth` deep,
    // each address in it told so.
    private global::app.type.@this Told(global::app.type.@this type, address.value.@this value, string? name = null, int depth = 0)
    {
        var row = type.Element is { } element && HasAddress(element) ? Told(element, value, name, depth + 1) : null;
        return new(type.Family, row != null ? type.Family.kind.Coin(row) : type.kind.IsEmpty ? null : type.kind, type.Strict, type.Template)
            { Schema = type.Schema is { IsAddress: true } address ? new address.value.entry.@this(address, value, name, depth) : type.Schema };
    }

    /// <summary>The next value of <paramref name="reader"/> as a slot of a list or a dict whose rows are each a
    /// <paramref name="row"/>: its characters, read when somebody asks for what is in it. What <see cref="Bare"/> wrote is of
    /// that type, with its record or none; any other record is as it says.</summary>
    internal object? Entry<TReader>(global::app.type.@this row, ref TReader reader)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Null()) return null;
        var token = reader.Peek();
        // a text is that text, whatever its characters look like: only an object may be a record
        var raw = token == global::app.type.format.TokenKind.String
            ? System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(reader.String()) : reader.RawValue();
        if (token == global::app.type.format.TokenKind.Object && context.Json.Typed(raw, reader.View, reader.Source) is { } data)
            return data.Error == null && data.Peek() is { IsNull: false, Type: var type } && (type.Equals(row.Unshaped) || type.Equals(row))
                ? As(data, _ => row) : data;
        var utf8 = new System.Text.Json.Utf8JsonReader(raw);
        utf8.Read();
        var bare = new item.kind.json.Reader(utf8, raw, reader.View, context, reader.Source);
        // rows that may be of several types say no one type: each is what its characters are, as in a plain list
        return row.Polymorphic ? context.Json.Entry(ref bare) : row.Read(ref bare);
    }

    /// <summary><paramref name="slot"/> as a list or a dict whose rows are each a <paramref name="row"/> writes it: one of
    /// that very type doesn't say it, since what it is in does.</summary>
    internal global::app.data.@this Bare(global::app.type.@this row, global::app.data.@this slot)
        => slot.Error == null && slot.Peek() is { IsNull: false } value && value.Type.Equals(row) ? As(slot, type => type.Unshaped) : slot;

    /// <summary>Whether <paramref name="item"/> is of <paramref name="type"/>, each opened to know.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Is(item.@this item, global::app.type.@this type)
        => (await Open(item)).Is(await context.App.type.list.schema.Open(type, context));

    // The whole may come as json's text; what is inside it is what it is.
    private item.@this Sent(global::app.type.@this type, item.@this item)
    {
        if (_place.Count > 0 || type.Name is not ("dict" or "list") || item is not item.text.@this text) return item;
        return Json(text) ?? (IsDeeper(text) ? throw Deeper(type, $"is nested deeper than {field.@this.Deepest}") : item);
    }

    // The value the walk stands at is too deep to walk, so nothing can say whether it is a `type`. It stops the whole check:
    // an answer that wasn't made could be taken for a yes, or for a no.
    private global::app.error.AppException Deeper(global::app.type.@this type, string message)
    {
        var problem = new global::app.error.validation.list.@this();
        problem.Add(Place(), "type", message);
        return new(new global::app.error.ValidationError((_root ?? this)._type ?? type, problem));
    }

    // Whether `text` is json nested deeper than data may be, as far as it can be read.
    private bool IsDeeper(item.text.@this text)
    {
        var reader = new System.Text.Json.Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(text.ToString()),
            new System.Text.Json.JsonReaderOptions { MaxDepth = int.MaxValue });
        try
        {
            while (reader.Read())
                if (reader.CurrentDepth >= field.@this.Deepest
                    && reader.TokenType is System.Text.Json.JsonTokenType.StartObject or System.Text.Json.JsonTokenType.StartArray) return true;
        }
        catch (System.Text.Json.JsonException) { }
        return false;
    }

    // --- a later write: what is written is asked, by the type of the field or the row it is written to, and no rule
    // about the whole it is written into ---

    /// <summary>The value <paramref name="into"/> holds with <paramref name="value"/> written at <paramref name="key"/>, or
    /// why it can't be. An <paramref name="isEmpty"/> one is there only to be written into: it is made the type, and its
    /// rules aren't asked. Not there when <paramref name="key"/> is no field of it: the variable says so. Null for a value
    /// that has nothing in it to write to.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this?> Write(global::app.data.@this into, string key, bool isIndex,
        global::app.data.@this value, bool isEmpty)
    {
        try
        {
            switch (await Read(into))
            {
                case item.dict.@this dict: return await Set((item.dict.@this)dict.Retype(await Open(dict)), key, value, isEmpty);
                case item.list.@this list:
                    return int.TryParse(key, out var at) && at >= 0 && at < list.CountRaw ? await list.SetAt(at, value, context)
                        : await list.Set(key, isIndex, value, context);
                default: return null;
            }
        }
        catch (global::app.error.AppException refused) { return context.Error(refused.Error); }
    }

    /// <summary><paramref name="list"/> with the row at <paramref name="at"/> become <paramref name="value"/>.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(item.list.@this list, int at, global::app.data.@this value)
    {
        var type = await Open(list);
        _type = type;
        return await Row(type, value, at) is { } row ? context.Ok(list.SetAt(at, row).Retype(type)) : Refused(type);
    }

    /// <summary><paramref name="list"/> with <paramref name="value"/> put in before the row at <paramref name="at"/>: a list
    /// as its rows.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Add(item.list.@this list, global::app.data.@this value, int at)
    {
        var type = await Open(list);
        _type = type;
        var item = await Read(value);
        var whole = list;
        foreach (var row in item.Enroll(new item.list.@this(context.App.type.list["list"]), value, -1, context).Items(context))
            if (await Row(type, row, at++) is { } made) whole = whole.Insert(at - 1, made);
        return Problem.Count > 0 ? Refused(type) : context.Ok(whole.Retype(type));
    }

    // `value` made a row of a list of `type`, at `at`; null when it doesn't fit.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this?> Row(global::app.type.@this type, global::app.data.@this value, int at)
    {
        var item = await Read(value);
        // one that says nothing of its rows takes any
        if (type.Element is not { } element) return Slot(value, item, item);
        var made = await Inside(element, item, null, at);
        if (made != null) Lost(element, made, item, $"[{at}]");
        return made == null || Problem.Count > 0 ? null : Slot(value, item, made);
    }

    // `dict` with `value` written at `name`; not there (`IsInitialized` false) when that is no field of it.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(item.dict.@this dict, string name,
        global::app.data.@this value, bool isEmpty)
    {
        var type = dict.Type;
        _type = type;
        var item = await Read(value);
        // by what the file says, never by which parts applied when the whole was made: this write may change that
        var said = type.Schema is { } schema && !ReferenceEquals(schema, schema.Said) ? Typed(type, schema.Said) : type;
        var its = said.Field(name);
        var parts = said.Schema?.Naming(name, its != null) ?? [];
        if (parts.Count > 0 || isEmpty && its != null) return await Set(dict, said, name, value, item, isEmpty, parts);
        if (its == null)
        {
            // one that says no fields has those of the parts that apply with this in it, and takes any name when none does
            var whole = said;
            if (said.Schema!.Property.Count == 0 && said.Schema.Parts().Exists(part => part.Schema?.Property.Count > 0))
                whole = Of(said, (await Settle(said, Opened(dict.Set(name, value)), [])).Part);
            return IsAny(whole) || whole.Field(name) != null ? AsSent(dict, name, value) : context.NotFound(name);
        }
        if (item.IsNull) return Emptied(dict, its);
        var made = await Inside(its.Type, item, name);
        if (made != null) Lost(its.Type, made, item, name);
        return made == null || Problem.Count > 0 ? Refused(type) : Written(dict, its, value, item, made);
    }

    // `dict` with `value`, that holds `item`, written in the field `name`, which `parts` say something of. It is what the
    // first of these says that takes it and loses nothing the file or a part of it names, or the first of them keeps: the
    // file with every part that applies to the value with this in it; with one that may apply later, since this may be
    // written before what makes it apply; alone. What nothing names or keeps is left out: a part that takes any name names
    // none. A file with no fields, and no part that applies or has to, takes it as it is.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(item.dict.@this dict, global::app.type.@this said, string name,
        global::app.data.@this value, item.@this item, bool isEmpty, System.Collections.Generic.List<global::app.type.@this> parts)
    {
        var (applies, wrong) = await Settle(said, Opened(dict.Set(name, value)), [], isMade: said.Schema?.IsAsked(name) != true);
        // with something wrong it is none of several it has to be one of, and what they say of the field is asked
        if (wrong.Count == 0 && IsAny(Of(said, applies))) return AsSent(dict, name, value);
        System.Collections.Generic.List<(property.@this Field, Answer Answer)> asked = [];
        // what the parts that apply answer, asked first
        var applied = new Answer(null, []);
        // each place in what was sent that the file or a part of it names, or that those refuse or keep
        System.Collections.Generic.HashSet<string>? known = null;
        foreach (var part in parts.Select(one => new System.Collections.Generic.List<whole.@this.Part> { new(one, false, []) }).Prepend(applies).Append([]))
        {
            if (Of(said, part).Field(name) is not { } field || asked.Exists(one => ReferenceEquals(one.Field, field))) continue;
            if (item.IsNull) return Emptied(dict, field);
            _place.Add((name, 0));
            var answer = isEmpty ? await Empty(field.Type, item) : await Fit(field.Type, item);
            _place.RemoveAt(_place.Count - 1);
            if (ReferenceEquals(part, applies)) applied = answer;
            if (answer is { Made: { } made, Problem.Count: 0 } && (Keeps(made, item) || (known ??= Known()).IsSubsetOf(Within(made, name))))
                return Written(dict, field, value, item, made);
            asked.Add((field, answer));
        }

        // one that made nothing has said why, so with no problem told there is something made
        var first = asked[0].Answer;
        Tell([.. first.Problem]);
        if (Problem.Count == 0) Lost((known ?? Known()).Except(Within(first.Made!, name), System.StringComparer.OrdinalIgnoreCase));
        return Refused(dict.Type);

        System.Collections.Generic.HashSet<string> Known()
        {
            var place = Within(item, name).ToHashSet(System.StringComparer.OrdinalIgnoreCase);
            place.IntersectWith(applied.Problem.Select(problem => problem.Field)
                .Concat(applied.Made == null ? [] : Within(applied.Made, name))
                .Concat(Named([.. said.Schema!.Every().Prepend(said).Select(type => type.Field(name)?.Type).OfType<global::app.type.@this>()], item, name)));
            return place;
        }
    }

    // Tells what the file names in `sent` that `made`, which a `type` that stands at `place` made of it, lacks; when nothing
    // else is wrong with it.
    private void Lost(global::app.type.@this type, item.@this made, item.@this sent, string place)
    {
        if (Problem.Count > 0 || Keeps(made, sent)) return;
        Lost(Named([type], sent, place).Except(Within(made, place), System.StringComparer.OrdinalIgnoreCase));
    }

    private void Lost(System.Collections.Generic.IEnumerable<string> place)
    {
        foreach (var lost in place) Problem.Add(lost, "properties", "would be lost: only a part of the schema that doesn't apply has it");
    }

    // Each place in `item`, which stands at `place` and may be any of `types`, that one of them names, or a part of one,
    // whether it applies or not.
    private System.Collections.Generic.IEnumerable<string> Named(System.Collections.Generic.List<global::app.type.@this> types, item.@this item, string place)
    {
        var all = types.SelectMany(type => (type.Schema?.Every() ?? []).Prepend(type)).ToList();
        var at = 0;
        var inside = item switch
        {
            item.dict.@this dict => dict.Entries(context).Select(entry => ($"{place}.{entry.Name}", entry.Peek(),
                all.Where(type => type.Name != "list").Select(type => type.Field(entry.Name)?.Type))),
            item.list.@this list => list.Items(context).Select(row => ($"{place}[{at++}]", row.Peek(),
                all.Where(type => type.Name == "list").Select(type => type.Element))),
            _ => [],
        };
        foreach (var (its, value, each) in inside)
        {
            System.Collections.Generic.List<global::app.type.@this> named = [.. each.OfType<global::app.type.@this>()];
            if (value.IsNull || named.Count == 0) continue;
            yield return its;
            foreach (var further in Named(named, value, its)) yield return further;
        }
    }

    // Whether a value of `type` has no fields that are said, and takes any name.
    private bool IsAny(global::app.type.@this type)
        => type.Element == null && type.Schema!.IsAny;

    // `dict` with `value` as `name`, of which nothing is said: its type says nothing of it either.
    private global::app.data.@this AsSent(item.dict.@this dict, string name, global::app.data.@this value)
    {
        var type = dict.Type.Schema?.Property[name] == null ? dict.Type
            : With(dict.Type, new property.@this { Name = name, Type = context.App.type.list["item"], Nullable = true });
        return context.Ok(dict.Set(name, value).Retype(type));
    }

    // Whether `made` has something everywhere `sent`, which it was made of, does. Both are slots as a dict or a list holds
    // them, since this is asked of each field of each row: a leaf of C#'s is made no value for it.
    private bool Keeps(object? made, object? sent)
    {
        sent = Held(sent);
        if (sent == null) return true;
        made = Held(made);
        if (made == null) return false;
        if (ReferenceEquals(made, sent)) return true;
        if (sent is item.dict.@this from)
        {
            var dict = made as item.dict.@this;
            foreach (var name in from.KeyNames)
                if (!Keeps(dict?.Has(name) == true ? dict.Stored(name) : null, from.Stored(name))) return false;
        }
        else if (sent is item.list.@this rows)
        {
            using var list = (made as item.list.@this)?.Slots().GetEnumerator();
            foreach (var row in rows.Slots())
                if (!Keeps(list?.MoveNext() == true ? list.Current : null, row)) return false;
        }
        return true;

        object? Held(object? slot)
        {
            if (slot is global::app.data.@this data) slot = data.Peek();
            if (slot is not (null or global::app.type.item.@this or System.IConvertible)) slot = global::app.type.item.@this.Create(slot, context);
            return slot is global::app.type.item.@this { IsNull: true } ? null : slot;
        }
    }

    // The type of a value of `said` that each of `part` applies to.
    private global::app.type.@this Of(global::app.type.@this said, System.Collections.Generic.IReadOnlyList<whole.@this.Part> part)
        => part.Count == 0 ? said : ((_root ?? this)._whole ??= new(context.App.type.list, context)).Of(said, part);

    // `dict` with `made`, what was made of `value`, in `field`.
    private global::app.data.@this Written(item.dict.@this dict, property.@this field, global::app.data.@this value, item.@this item, item.@this made)
        => context.Ok(dict.Set(field.Name, Slot(value, item, made)).Retype(With(dict.Type, field)));

    // Each place in `item`, which stands at `place`, that holds something, as a problem says it.
    private System.Collections.Generic.IEnumerable<string> Within(item.@this item, string place)
    {
        var at = 0;
        var inside = item switch
        {
            item.dict.@this dict => dict.Entries(context).Select(entry => ($"{place}.{entry.Name}", entry.Peek())),
            item.list.@this list => list.Items(context).Select(row => ($"{place}[{at++}]", row.Peek())),
            _ => [],
        };
        return inside.Where(one => !one.Item2.IsNull).SelectMany(one => Within(one.Item2, one.Item1).Prepend(one.Item1));
    }

    // `dict` with nothing in `field`, as if it hadn't been sent.
    private global::app.data.@this Emptied(item.dict.@this dict, property.@this field)
    {
        var type = dict.Type;
        if (field.Nullable)
            return context.Ok(dict.Set(field.Name, new item.@null.@this(field.Type)).Retype(With(type, field)));
        if (field.Default != null) return context.Ok(dict.Set(field.Name, field.Default).Retype(With(type, field)));
        foreach (var rule in type.Schema?.Said.Rule ?? []) rule.Emptied(field.Name, this);
        return Problem.Count > 0 ? Refused(type) : context.Ok(dict.Remove(field.Name).Retype(type));
    }

    /// <summary>What a field of <paramref name="type"/> that wasn't sent is, for a write into it: as if it had been sent
    /// empty, with its defaults and no rule asked; or why there is no writing into one.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Empty(global::app.type.@this type)
    {
        var types = context.App.type.list;
        var answer = await Empty(type, type.Name == "list" ? new item.list.@this(types["list"]) : new item.dict.@this(types["dict"]));
        Tell([.. answer.Problem]);
        return answer.Made == null || Problem.Count > 0 ? Refused(type) : context.Ok(answer.Made);
    }

    private async System.Threading.Tasks.ValueTask<Answer> Empty(global::app.type.@this type, item.@this item)
    {
        var walk = new @this(this);
        var made = await walk.Made(type, item);
        // of no type yet, it is one of those the schema says
        if (made != null && type is { Polymorphic: true, Schema: { } schema }) made = made.Retype(Typed(made.Type, schema));
        return new(made, walk.Problem.Items().ToList());
    }

    // `value`, which held `item`, holding what was made of it: what it has beside its value stays with it.
    private global::app.data.@this Slot(global::app.data.@this value, item.@this item, item.@this made)
    {
        var slot = value.Copy(context);
        if (!ReferenceEquals(made, item)) slot.SetValue(made);
        return slot;
    }

    // `type` for a value that `field` was written in: it is what that field of the value is now.
    private global::app.type.@this With(global::app.type.@this type, property.@this field)
    {
        if (ReferenceEquals(type.Schema?.Property[field.Name]?.Type, field.Type) || type.Element is { } element && ReferenceEquals(element, field.Type))
            return type;
        var its = type.Schema!;
        var fields = new property.list.@this();
        foreach (var one in its.Property) fields.Add(one);
        fields.Set(field);
        return Typed(type, new value.@this(its, fields, its.Rule, its.All));
    }

    /// <summary>The error for all that is told of a value that was to be a <paramref name="type"/>.</summary>
    internal global::app.data.@this Refused(global::app.type.@this type) => context.Error(new global::app.error.ValidationError(type, Problem));

    // --- the parts of a schema that apply to a value ---

    /// <summary>What a type answers for the value the walk stands at: what it made of it, and what is wrong with it.</summary>
    internal readonly record struct Answer(item.@this? Made, System.Collections.Generic.IReadOnlyList<global::app.error.validation.@this> Problem);

    // The walk the value came to: it keeps, while the check lasts, what each type answered for a value at its place, what it
    // answered of the value by itself, the types of the parts that applied put together, and each value opened. A type that
    // names itself is asked once at each level.
    private readonly @this? _root;
    private System.Collections.Generic.Dictionary<(object Type, object Value, string Place), Answer>? _answer;
    private System.Collections.Generic.Dictionary<(object Type, object Value, string Place), Answer>? _look;
    private whole.@this? _whole;
    private System.Collections.Generic.Dictionary<object, item.@this>? _opened;

    // A value whose schema may have other parts of it apply: which do is settled first, and then it is made once, by the one
    // type of them all.
    private async System.Threading.Tasks.ValueTask<item.@this?> Whole(global::app.type.@this type, item.@this item)
    {
        item = Opened(item);
        var look = await Look(type, item);
        // of the wrong type, it is nothing the parts could be asked of
        if (look.Made == null)
        {
            Tell([.. look.Problem]);
            return null;
        }
        var (part, wrong) = await Settle(type, item, []);
        var whole = type;
        if (part.Count > 0)
        {
            whole = ((_root ?? this)._whole ??= new(context.App.type.list, context)).Of(type, part);
            // of no type by itself, it is what the part says
            item = Sent(whole, item);
            look = await Look(whole, item);
        }
        Tell([.. look.Problem]);
        if (look.Made is not { } made) return null;
        foreach (var rule in whole.Schema?.Rule ?? [])
            if (rule.Turn == 2) rule.Check(item, made, this);
        var place = Place();
        var told = Problem.Items().Select(problem => problem.Field).ToHashSet();
        Tell(wrong.FindAll(one => one.Field == place || !told.Contains(one.Field)));
        // a value that nothing says the type of is one of the schema it goes by
        return part.Count == 0 || made.IsNull || !whole.Polymorphic || whole.Schema?.Name == null ? made
            : made.Retype(Typed(made.Type, whole.Schema));
    }

    // Which parts of `type`'s schema apply to `item`, theirs too, and what is wrong with it whichever do. `around` is what is
    // told of it already. One that `isMade` is a value of `type` already, wherever a part asks about it.
    private async System.Threading.Tasks.ValueTask<(System.Collections.Generic.List<whole.@this.Part> Part,
        System.Collections.Generic.List<global::app.error.validation.@this> Wrong)> Settle(global::app.type.@this type, item.@this item,
        System.Collections.Generic.List<global::app.error.validation.@this> around, bool isMade = false)
    {
        System.Collections.Generic.List<whole.@this.Part> part = [];
        System.Collections.Generic.List<global::app.error.validation.@this> wrong = [];
        if (type.Schema == null || !System.Array.Exists(type.Schema.Rule, rule => rule.Turn == 1)) return (part, wrong);
        var look = isMade ? new Answer(item, []) : await Look(type, item);
        if (look.Made == null) return (part, wrong);
        around = [.. around, .. look.Problem];
        var walk = new @this(this);
        walk.Tell(around);
        var known = walk.Problem.CountRaw;
        // a field that wasn't sent is its default before it is asked about
        var filled = Filled(type, item);
        foreach (var rule in type.Schema.Rule)
        {
            if (rule.Turn != 1 || await rule.Part(filled, walk) is not { } applies) continue;
            var (each, its) = await Settle(applies, filled, around);
            part.Add(new(applies, rule.Names, each));
            wrong.AddRange(its);
        }
        wrong.AddRange(walk.Problem.Items().Skip(known));
        return (part, wrong);
    }

    // What `type` answers for `item` by itself, before any part of its schema is asked. Nothing is told.
    private async System.Threading.Tasks.ValueTask<Answer> Look(global::app.type.@this type, item.@this item)
    {
        var kept = (_root ?? this)._look ??= new(new Same());
        var key = (type, item, Place());
        if (kept.TryGetValue(key, out var known)) return known;
        var walk = new @this(this);
        var made = await walk.Made(type, item);
        if (made != null)
            foreach (var rule in type.Schema?.Rule ?? [])
                if (rule.Turn == 0) rule.Check(item, made, walk);
        return kept[key] = new(made, walk.Problem.Items().ToList());
    }

    // `item` with what is in it read once, so that every part asks about the same values: one that holds its values already
    // is as it is, and one over C#'s own makes a value at each read.
    private item.@this Opened(item.@this item)
    {
        if (item.IsLeaf) return item;
        var kept = (_root ?? this)._opened ??= new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
        if (kept.TryGetValue(item, out var known)) return known;
        var opened = item;
        if (item is item.dict.@this dict)
        {
            foreach (var name in dict.KeyNames)
                if (IsMadeAtRead(dict.Stored(name))) dict = dict.Set(name, dict.Get(name, context));
            if (!ReferenceEquals(dict, item)) opened = dict.Retype(item.Type);
        }
        else if (item is item.list.@this list)
        {
            var at = 0;
            foreach (var slot in list.Slots())
            {
                if (IsMadeAtRead(slot)) list = list.SetAt(at, list.At(at, context)!);
                at++;
            }
            if (!ReferenceEquals(list, item)) opened = list.Retype(item.Type);
        }
        kept[opened] = opened;
        return kept[item] = opened;

        // a leaf of C#'s is made anew too, and there is nothing in it to walk
        bool IsMadeAtRead(object? slot) => slot is not (null or global::app.data.@this or global::app.type.item.@this or System.IConvertible);
    }

    // A walk of its own that stands where `asker` stands: as deep, and not at the whole when that isn't.
    private @this(@this asker) : this(asker.Context)
    {
        _root = asker._root ?? asker;
        _place.AddRange(asker._place);
    }

    /// <summary>What <paramref name="type"/> answers for <paramref name="item"/>, the value the walk stands at. Nothing is
    /// told.</summary>
    internal async System.Threading.Tasks.ValueTask<Answer> Fit(global::app.type.@this type, item.@this item)
    {
        // a stack that overflows can't be caught, and ends the process
        if (!System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
            throw Deeper(type, "is nested too deep to check by its schema");
        var kept = (_root ?? this)._answer ??= new(new Same());
        var key = (type, item, Place());
        if (kept.TryGetValue(key, out var known)) return known;
        var walk = new @this(this);
        try
        {
            var made = await walk.Start(type, item);
            return kept[key] = new(made, walk.Problem.Items().ToList());
        }
        // Thrown anew, its trace starts over. Else it grows by each method it passes, thousands of them, and copying it at
        // each takes a minute.
        catch (global::app.error.AppException stopped) { throw stopped; }
    }

    // One type and one value are the very same objects.
    private sealed class Same : System.Collections.Generic.IEqualityComparer<(object Type, object Value, string Place)>
    {
        public bool Equals((object Type, object Value, string Place) one, (object Type, object Value, string Place) other)
            => ReferenceEquals(one.Type, other.Type) && ReferenceEquals(one.Value, other.Value) && one.Place == other.Place;

        public int GetHashCode((object Type, object Value, string Place) key)
            => System.HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Type),
                System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Value), key.Place);
    }

    /// <summary>What <paramref name="answer"/> says is wrong at a place where nothing is told yet.</summary>
    internal System.Collections.Generic.List<global::app.error.validation.@this> Untold(Answer answer)
    {
        if (answer.Problem.Count == 0 || Problem.Count == 0) return [.. answer.Problem];
        var told = Problem.Items().Select(problem => problem.Field).ToHashSet();
        return answer.Problem.Where(problem => !told.Contains(problem.Field)).ToList();
    }

    /// <summary>These are wrong with the value the walk stands at.</summary>
    internal void Tell(System.Collections.Generic.List<global::app.error.validation.@this> problem)
    {
        // two that ask may each find the same thing
        foreach (var one in problem)
            if (!Problem.Items().Any(told => told.Field == one.Field && told.Message == one.Message)) Problem.Add(one.Field, one.Rule, one.Message);
    }

    /// <summary>What the value the walk stands at lacks, in words that name its fields from here
    /// (<c>email is required</c>).</summary>
    internal string Lack(System.Collections.Generic.List<global::app.error.validation.@this> problem)
    {
        var place = Place();
        // a few are enough to see which it is, and one that lists others itself would grow at each level
        return string.Join(" and ", problem.Take(3).Select(one =>
            (one.Field == place ? "it" : one.Field[place.Length..].TrimStart('.')) + " " + (one.Message.Length > 100 ? "doesn't fit" : one.Message)));
    }

    // Each value whose defaults were filled in: every part is asked about the one that was made.
    private System.Collections.Generic.Dictionary<(object Type, object Value, string Place), item.@this>? _filled;

    /// <summary><paramref name="item"/> as it came, with the fields of <paramref name="type"/> that weren't sent as they are
    /// then.</summary>
    private item.@this Filled(global::app.type.@this type, item.@this item)
    {
        if (item is not item.dict.@this dict || !type.Schema!.Property.Any(field => field.Default != null)) return item;
        var kept = (_root ?? this)._filled ??= new(new Same());
        return kept.TryGetValue((type.Schema, item, ""), out var known) ? known : kept[(type.Schema, item, "")] = Fill(type, dict);
    }

    private item.dict.@this Fill(global::app.type.@this type, item.dict.@this dict)
    {
        var entries = new System.Collections.Generic.Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var entry in dict.Entries(context)) entries[entry.Name] = entry;
        foreach (var field in type.Schema!.Property)
            if (field.Default != null && (dict.Get(field.Name, context)?.Peek() is null or { IsNull: true } && !(dict.Has(field.Name) && field.Nullable)))
                entries[field.Name] = field.Default;
        return new item.dict.@this(entries, dict.Type);
    }

    private global::app.type.@this Typed(global::app.type.@this type, schema.@this? schema)
        => new(type.Family, type.kind.IsEmpty ? null : type.kind, false, type.Template) { Schema = schema };

    private async System.Threading.Tasks.ValueTask<item.@this?> Made(global::app.type.@this type, item.@this item)
    {
        if (type.Polymorphic) return item;
        if (item is item.sensitive.@this && type.Name != "sensitive")
        {
            Problem.Add(Place(), "type", $"is a secret, and must be {field.@this.Must(type)}"
                + (type.Name == "text" ? ": a file says that a field is one with \"format\": \"sensitive\"" : ""));
            return null;
        }
        // a dict and a list tell what is wrong inside them, and are made of the rest
        if (type.Name == "dict" && item is item.dict.@this dict) return await Dict(type, dict);
        if (type.Name == "list" && item is item.list.@this list) return await List(type, list);

        // a rule that takes no such value has told so itself. What was kept is asked by what it is, not by where its schema is
        var content = type.Schema != null && item.Type.Schema is { IsAddress: true } ? item.Retype(Typed(item.Type, null)) : item;
        if (type.Schema != null)
            foreach (var rule in type.Schema.Rule)
                if (rule.From(content, type, this) is { } from) content = from;
                else return null;
        var made = Of(type, content);
        // json has no word for NaN, or for a number with no end
        var isWritable = (made as item.number.@this)?.BoxedValue switch
        {
            double number => double.IsFinite(number),
            float number => float.IsFinite(number),
            System.Half number => System.Half.IsFinite(number),
            _ => true,
        };
        // it holds the schema that is asked of it, with the kind it was made: a class says nothing of schemas
        if (made != null && isWritable)
            return type.Schema == null || ReferenceEquals(made.Type.Schema, type.Schema) ? made
                : made.Retype(type.Kinded(made.Type.kind.IsEmpty ? null : made.Type.kind.Name));
        Problem.Add(Place(), "type", $"must be {field.@this.Must(type)}");
        return null;
    }

    /// <summary>What <paramref name="type"/> makes of <paramref name="content"/>, a value with nothing in it to walk; null
    /// when it makes none. A structure is made nothing else, but one that is the type already (an image) is its own
    /// content.</summary>
    internal item.@this? Of(global::app.type.@this type, item.@this content)
    {
        if (content.IsNull || type.Name is "dict" or "list" || !content.IsLeaf && content.Type.Name != type.Name) return null;
        var made = type.Make(content, _refusal ??= new global::app.data.@this("", context: context));
        if (made == null) _refusal = null;
        return made;
    }

    // Where a type says why it refuses a value; one for the walk until a type has.
    private global::app.data.@this? _refusal;

    // The value of the field `name`, or of the row `at`, made a `type`.
    private async System.Threading.Tasks.ValueTask<item.@this?> Inside(global::app.type.@this type, item.@this item, string? name, int at = 0)
    {
        _place.Add((name, at));
        // counted before it is walked: what is sent could be nested deeper than the stack is
        if (_place.Count >= field.@this.Deepest && !item.IsLeaf) throw Deeper(type, $"is nested deeper than {field.@this.Deepest}");
        item.@this? made;
        if (_root == null || item.IsLeaf) made = await Start(type, item);
        // inside a part, what is there may be asked by each part and at each level: it is answered once
        else
        {
            var answer = await Fit(type, item);
            Tell([.. answer.Problem]);
            made = answer.Made;
        }
        _place.RemoveAt(_place.Count - 1);
        return made;
    }

    private async System.Threading.Tasks.ValueTask<item.@this> Dict(global::app.type.@this type, item.dict.@this dict)
    {
        var each = type.kind as item.dict.kind.element.@this;
        // a dict that says neither its fields nor what each is takes any
        if (each == null && type.Schema is not { Property.Count: > 0 }) return dict.Retype(type);

        // filled whole before the dict is made of it: a dict changed is a new dict
        var entries = new System.Collections.Generic.Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var property in type.Schema?.Property ?? [])
        {
            var item = dict.Get(property.Name, context) is { } sent ? await Read(sent) : null;
            // a null the schema doesn't take is as a field not sent
            if (item is { IsNull: true } && property.Nullable) entries[property.Name] = new item.@null.@this(property.Type);
            else if (item is null or { IsNull: true })
            {
                if (property.Default is not global::app.type.item.@this @default) continue;
                // put together from several, the field may ask more of it than the one that says it
                if (@default.IsNull || !@default.IsLeaf && property.Type.Polymorphic || @default.Type.Is(property.Type)) entries[property.Name] = @default;
                else if (await Inside(property.Type, @default, property.Name) is { } made) entries[property.Name] = made;
            }
            else if (await Inside(property.Type, item, property.Name) is { } value) entries[property.Name] = value;
        }
        // a dict of one type takes any name, beside the fields its schema has
        if (each != null)
            foreach (var entry in dict.Entries(context))
            {
                if (type.Schema?.Property[entry.Name] != null) continue;
                // of any value: as it came, unread
                if (each.IsAny) { entries[entry.Name] = dict.Stored(entry.Name); continue; }
                var item = await Read(entry);
                // a null its type doesn't take is as a value not sent
                if (item.IsNull && each.Element.Schema?.Nullable != true) continue;
                if (await Inside(each.Element, item, entry.Name) is { } value) entries[entry.Name] = value;
            }
        return new item.dict.@this(entries, type);
    }

    private async System.Threading.Tasks.ValueTask<item.@this> List(global::app.type.@this type, item.list.@this list)
    {
        // one that says nothing of its rows is only named by its schema
        if (type.kind is not item.list.kind.element.@this { Element: var element })
            return type.Schema == null ? list : list.Retype(type);
        var rows = new System.Collections.Generic.List<item.@this>();
        var at = 0;
        foreach (var row in list.Items(context))
            if (await Inside(element, await Read(row), null, at++) is { } value) rows.Add(value);
        return new item.list.@this(rows, type);
    }

    /// <summary>The value the walk stands at breaks <paramref name="rule"/>.</summary>
    internal void Tell(global::app.type.rule.@this rule, string message) => Problem.Add(Place(), rule.Word, message);

    /// <summary>The field <paramref name="name"/>, of the dict the walk stands in, breaks <paramref name="rule"/>.</summary>
    internal void Tell(string name, global::app.type.rule.@this rule, string message)
        => Problem.Add(Place(name), rule.Word, message);

    /// <summary>Whether something is told of the field <paramref name="name"/> already.</summary>
    internal bool IsTold(string name)
    {
        var place = Place(name);
        return Problem.Items().Any(problem => problem.Field == place);
    }

    private string Place(string name) => _place.Count == 0 ? name : $"{Place()}.{name}";

    // Where the walk stands, as a problem says it: `items[2].count`, `[1].id`, empty for the value itself.
    private string Place()
    {
        var place = new System.Text.StringBuilder();
        foreach (var (name, at) in _place)
        {
            if (name == null) { place.Append('[').Append(at).Append(']'); continue; }
            if (place.Length > 0) place.Append('.');
            place.Append(name);
        }
        return place.ToString();
    }

    private item.@this? Json(item.text.@this text)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(text.ToString());
            return context.Json.Parse(document.RootElement.Clone()) as item.@this;
        }
        catch (System.Text.Json.JsonException) { return null; }
    }

    private async System.Threading.Tasks.ValueTask<item.@this> Read(global::app.data.@this value)
    {
        var item = await value.Value();
        return value.Success ? item : throw new global::app.error.AppException(value.Error!);
    }
}
