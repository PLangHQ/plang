namespace app.type.item.kind.reflection;

/// <summary>
/// The <c>*</c> kind — the catch-all for any object with no registered format: navigate/write
/// it by reflecting its properties. A POCO host (goal/step/action, a third-party object)
/// resolves here. Owns the SHAPE walk; a format kind (json) owns bridging its content to the
/// reader. Also owns <see cref="Read"/> — the reflection deserializer that builds ANY host CLR
/// type from a reader (object or collection target), which json's <c>Clr</c> drives.
/// </summary>
public sealed class @this : global::app.type.kind.@this<global::app.type.item.@this>
{
    public @this(global::app.type.@this owner) : base("*", owner) { }

    /// <summary>The reflection kind of a class-built item type — for a write or a C# lowering with no context to name
    /// the app (a value born without one, through an operator).</summary>
    internal static readonly @this Fallback = new(new global::app.type.@this("item", typeof(global::app.type.item.@this)));

    // A C# host carrier, never a type a program names: the builder's kind follow-up leaves it out.
    protected override bool? OwnInternal => true;

    // Descend one property. A name is read ignoring its case; a derived type's property shadows a base one (bottom-up,
    // each type's own). Two members of one type that the name matches is the program's error, naming both — never one
    // picked over the other. List index / dict key are NOT here — the list/dict kinds own those; navigation re-derives
    // to them per hop.
    public override (bool, object?) Descend(object obj, string key, bool isIndex, global::app.actor.context.@this ctx)
    {
        if (Reflect(obj.GetType(), key) is { } prop) return (true, prop.GetValue(obj));
        // A member that answers as its asker (the app's name, as the asker's settings have it) is a one-context
        // method the catalog lists as a property — read the same, with the asker's context.
        var member = Method(obj.GetType(), key, m => System.Attribute.IsDefined(m, typeof(global::app.LlmBuilderAttribute))
            && m.ReturnType != typeof(void)
            && m.GetParameters() is [{ ParameterType: var p }] && p == typeof(global::app.actor.context.@this));
        return member == null ? (false, null) : (true, member.Invoke(obj, System.Reflection.BindingFlags.DoNotWrapExceptions, null, [ctx], null));
    }

    /// <summary>The property <paramref name="key"/> names on <paramref name="class"/>, its case ignored, among those
    /// <paramref name="only"/> takes (all, when none is given): the most derived type's own, a base's only when no type
    /// below it has one. Two of one type that it names is the error naming both. The one lookup a member is found by —
    /// read and written here, written on an item (<see cref="global::app.type.item.@this.Set"/>), and an item's marked
    /// surface (<see cref="global::app.type.item.@this.Member"/>).</summary>
    internal static System.Reflection.PropertyInfo? Reflect(System.Type @class, string key,
        System.Func<System.Reflection.PropertyInfo, bool>? only = null)
    {
        const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly;
        for (var t = @class; t != null; t = t.BaseType)
        {
            var named = t.GetProperties(Own)
                .Where(p => p.GetIndexParameters().Length == 0 && string.Equals(p.Name, key, System.StringComparison.OrdinalIgnoreCase)
                    && (only == null || only(p)))
                .ToArray();
            if (named.Length > 1) throw Twice(@class, key, named.Select(p => p.Name));
            if (named.Length == 1) return named[0];
        }
        return null;
    }

    /// <summary>The method <paramref name="key"/> names on <paramref name="class"/>, its case ignored, among those
    /// <paramref name="only"/> takes (all, when none is given); its overloads are one name, and two names that differ
    /// only by case is the error naming both.</summary>
    internal static System.Reflection.MethodInfo? Method(System.Type @class, string key,
        System.Func<System.Reflection.MethodInfo, bool>? only = null)
    {
        var named = @class.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(m => !m.IsSpecialName && string.Equals(m.Name, key, System.StringComparison.OrdinalIgnoreCase)
                && (only == null || only(m)))
            .ToArray();
        var names = named.Select(m => m.Name).Distinct().ToArray();
        if (names.Length > 1) throw Twice(@class, key, names);
        return named.FirstOrDefault();
    }

    // The error for a name two members of one type answer to: plang reads names ignoring case, so it can't tell them apart.
    private static global::app.error.AppException Twice(System.Type @class, string key, System.Collections.Generic.IEnumerable<string> names)
        => new(new global::app.error.@this(
            $"`{(typeof(global::app.type.item.@this).IsAssignableFrom(@class) ? global::app.type.item.@this.NameOf(@class) : @class.Name)}` "
            + $"has two members named {key}: " + string.Join(", ", names.Select(n => $"`{n}`")), "AmbiguousMember", 400));

    public override System.Collections.Generic.IEnumerable<global::app.data.@this> Enumerate(
        object obj, global::app.actor.context.@this ctx)
    {
        foreach (var p in obj.GetType().GetProperties(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            yield return new global::app.data.@this(p.Name, p.GetValue(obj), context: ctx);
    }

    // Write a child onto a host by reflection — the mirror of Descend: find the property, let the
    // value lower itself to the property's type (value.Clr(PropertyType) — a clr(json) builds the
    // host shape there), set it in place. Returns the host carried as a clr. Only a public setter is a
    // program's to write: an internal one sets a birth fact (a step's place in its goal), which plang never writes.
    public override global::System.Threading.Tasks.ValueTask<global::app.type.item.@this> Set(
        object host, string key, bool isIndex, object? value, global::app.actor.context.@this ctx)
    {
        var prop = Reflect(host.GetType(), key);
        if (prop?.SetMethod is not { IsPublic: true })
            throw new global::app.error.AppException(new global::app.error.@this(
                $"'{host.GetType().Name}' has no writable property '{key}'", "NoAddedMember", 404));
        if (value is global::app.type.item.@this iv && !prop.PropertyType.IsInstanceOfType(value))
            value = iv.Clr(prop.PropertyType);
        prop.SetValue(host, value, System.Reflection.BindingFlags.DoNotWrapExceptions, null, null, null);
        return new(new global::app.type.clr.@this(host, ctx));
    }

    // The inverse of item's tagged write: build a host CLR object by reflecting the props its read's view shows, pulling
    // each off the format-agnostic reader (wire order drives, unknown names skip, missing names
    // keep the property default). A collection host (List<action>) reads as an
    // array of its element; List<Data> props hand their bytes to the @schema:data reader
    // (%var%-born / template / signing byte-identical).
    public object? Read<TReader>(ref TReader reader, global::System.Type target)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Null()) return null;

        // Collection host — an array of its element type (GoalSteps→step, step.Action→action).
        // Build the elements into a List<element>, then materialize the target: a List<T>/IList<T>
        // IS that list; a read-only domain wrapper (action.list, step.list — IReadOnlyList<T>, no
        // parameterless ctor) takes the sequence through its ctor; a mutable ICollection<T> fills
        // via Add. The target owns HOW it holds the sequence — reflection just supplies it.
        var element = Element(target);
        if (element != null)
        {
            var listType = typeof(global::System.Collections.Generic.List<>).MakeGenericType(element);
            var inner = (global::System.Collections.IList)global::System.Activator.CreateInstance(listType)!;
            reader.BeginArray();
            while (reader.NextElement()) inner.Add(Value(ref reader, element));
            reader.EndArray();

            if (target.IsInstanceOfType(inner)) return inner;   // List<T> / IList<T> / IReadOnlyList<T> target — the list IS it
            var seqCtor = target.GetConstructor(new[] { typeof(global::System.Collections.Generic.IReadOnlyList<>).MakeGenericType(element) })
                       ?? target.GetConstructor(new[] { typeof(global::System.Collections.Generic.IEnumerable<>).MakeGenericType(element) })
                       ?? target.GetConstructor(new[] { listType });
            if (seqCtor != null) return seqCtor.Invoke(System.Reflection.BindingFlags.DoNotWrapExceptions, null, new object[] { inner }, null);

            var coll = global::System.Activator.CreateInstance(target)!;   // mutable collection with a parameterless ctor
            var add = typeof(global::System.Collections.Generic.ICollection<>).MakeGenericType(element).GetMethod("Add")!;
            foreach (var el in inner) add.Invoke(coll, System.Reflection.BindingFlags.DoNotWrapExceptions, null, new[] { el }, null);
            return coll;
        }

        // Object host — the props the read's view shows, matched to wire names (the same selector Output writes).
        var host = global::System.Activator.CreateInstance(target)!;
        var byName = new global::System.Collections.Generic.Dictionary<string, global::System.Reflection.PropertyInfo>(
            global::System.StringComparer.OrdinalIgnoreCase);
        foreach (var entry in Tagged.PropertiesFor(target, reader.View))
            byName[entry.WireName] = entry.Property;

        reader.BeginObject();
        while (reader.NextName(out var name))
        {
            if (byName.TryGetValue(name, out var prop) && prop.CanWrite)
                prop.SetValue(host, Value(ref reader, prop.PropertyType), System.Reflection.BindingFlags.DoNotWrapExceptions, null, null, null);
            else
                reader.Skip();
        }
        reader.EndObject();
        return host;
    }

    /// <summary>
    /// The record-from-slots source — the same verb, a second source beside the token-stream
    /// <see cref="Read{TReader}"/>: build a settable-prop host from a live <c>dict</c>'s slots
    /// (the same <c>[Store]</c> wire-name selector Output writes). The values are already items,
    /// so each lowers ITSELF via its own <c>Clr</c> — no tokenizing the dict to re-read it. A
    /// nested record property recurses (its dict's <c>Clr</c> lands back here); a list of records
    /// is the list kind's job, element by element.
    /// </summary>
    public object? Read(global::app.type.item.dict.@this slots, global::System.Type target)
        => Read(slots, global::System.Activator.CreateInstance(target)!, null);

    /// <summary>
    /// The same read into a given <paramref name="host"/> — one that isn't built from its slots (the app, whose
    /// identity is read back from its <c>app.pr</c>). Only the host's <c>[Store]</c> members are written: the
    /// face Output wrote is the face read back, and a slot naming anything else is passed over. A member that
    /// holds a plang value (a datetime) is made by its own type, as <paramref name="context"/>'s types have it.
    /// </summary>
    public object Read(global::app.type.item.dict.@this slots, object host, global::app.actor.context.@this? context)
        => Read(slots, host, context, global::app.View.Store);

    /// <summary>The same read in <paramref name="view"/>: the members that view shows are written, each plang member
    /// made as that view makes it (<see cref="global::app.View.Make"/>: a goal in the snapshot from its key) — a slot
    /// written with a type of its own (a value whose class isn't the member's) made as that type. A member the host was
    /// born holding (no setter, its value live) reads what it wrote into that value, in turn and in the order declared; a
    /// host that is a context is the context what it holds reads in.</summary>
    internal object Read(global::app.type.item.dict.@this slots, object host, global::app.actor.context.@this? context,
        global::app.View view)
    {
        var target = host.GetType();
        context = host as global::app.actor.context.@this ?? context;
        // Index the dict's keys by name, case-insensitive — matching the IReader Read's key
        // policy (a hand-built plang dict's keys aren't guaranteed to match the wire-name casing).
        var byName = new global::System.Collections.Generic.Dictionary<string, string>(
            global::System.StringComparer.OrdinalIgnoreCase);
        foreach (var key in slots.KeyNames) byName[key] = key;

        // Every value is made before any is written, so a slot that can't be read leaves the host as it was; what a
        // member the host was born holding wrote reads into it after.
        var values = new global::System.Collections.Generic.List<(global::System.Reflection.PropertyInfo, object?)>();
        var hosts = new global::System.Collections.Generic.List<(object, global::app.type.item.dict.@this)>();
        foreach (var entry in Tagged.PropertiesFor(target, view))
        {
            var member = entry.Property;
            if (!byName.TryGetValue(entry.WireName, out var key)) continue;
            var type = member.PropertyType;
            var slot = context != null ? slots.Get(key, context) : null;
            if (!member.CanWrite)
            {
                // a value made as its own type (a frame's caller) is made by its owner, never read into
                if (slot != null && (slot.Type == null || slot.Type.ClrType == typeof(global::app.type.item.dict.@this))
                    && member.GetValue(host) is { } value
                    && Made(slot, context!.App.type.list[typeof(global::app.type.item.dict.@this)], context, view) is global::app.type.item.dict.@this dict)
                    hosts.Add((value, dict));
                continue;
            }
            // A plang member is made as the view makes its type; a Data member is the row whole, as it was written (its
            // value and properties read when they are read); any other entry lowers ITSELF to the property's CLR type —
            // at the exit door, no context.
            values.Add((member, context != null && typeof(global::app.type.item.@this).IsAssignableFrom(type)
                ? slot != null ? Made(slot, context.App.type.list[type], context, view) : null
                : context != null && type == typeof(global::app.data.@this) ? slot
                : Lowered(slots, key, type)));
        }
        foreach (var (property, value) in values)
            property.SetValue(host, value, System.Reflection.BindingFlags.DoNotWrapExceptions, null, null, null);
        foreach (var (value, dict) in hosts) Read(dict, value, context, view);
        return host;
    }

    // What a slot holds, as the member's C# type; one that has no such form is the error, naming the member and what kind
    // of value it was given, never the value (it may be a secret). The slot is asked as stored: the read may have no
    // context, and a raw one (a C# value) is only a value.
    private object? Lowered(global::app.type.item.dict.@this slots, string key, global::System.Type type)
    {
        try { return slots.Clr(key, type); }
        // no cast to it, or a C# type nothing can be made as (a text from a dict)
        catch (global::System.Exception none) when (none is global::System.InvalidCastException or global::System.MissingMethodException)
        {
            var slot = slots.Stored(key);
            var value = slot is global::app.data.@this data ? data.Peek() : slot as global::app.type.item.@this;
            throw new global::app.error.AppException(new global::app.error.@this(
                $"'{key}' can't be made from the {value?.Type.Name ?? "value"} it was given", "CreateItemDeclined", 400)
                { Exception = none });
        }
    }

    // What a slot holds, made as the member's type, or as its own when it was written with one below the member's: a
    // value already of that type is itself, any other (one still unread) is made as the view makes it.
    private static global::app.type.item.@this? Made(global::app.data.@this slot, global::app.type.@this type,
        global::app.actor.context.@this context, global::app.View view)
    {
        if (slot.Type is { ClrType: { } clr } && type.ClrType is { } member && clr != member && member.IsAssignableFrom(clr))
            type = slot.Type;
        return slot.Peek() is { } value && type.ClrType?.IsInstanceOfType(value) == true
            ? value
            : view.Make(type, slot.Peek(), context);
    }

    // Read one value AS its declared CLR type off the reader.
    private object? Value<TReader>(ref TReader reader, global::System.Type type)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var t = global::System.Nullable.GetUnderlyingType(type) ?? type;
        if (reader.Null()) return null;

        if (t == typeof(string)) return reader.String();
        if (t == typeof(bool)) return reader.Bool();
        if (t == typeof(int)) return (int)reader.Long();
        if (t == typeof(long)) return reader.Long();
        if (t.IsEnum)
        {
            // the one member it names, or whose number it is; several names, or a number no member has, are none
            var symbol = reader.Peek() == global::app.type.format.TokenKind.Number ? reader.Long().ToString() : reader.String().Trim();
            var names = global::System.Enum.GetNames(t);
            foreach (var name in names)
            {
                var member = global::System.Enum.Parse(t, name);
                if (string.Equals(name, symbol, System.StringComparison.OrdinalIgnoreCase)
                    || global::System.Enum.Format(t, member, "D") == symbol) return member;
            }
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                $"'{symbol}' is none of the options. Valid: {string.Join(", ", names)}", "ChoiceInvalid", 400));
        }

        // A plang member (a path, a choice, any value) is read by its type's reader in the read's view, as View.Make
        // reads one from a record — never reflect-constructed as a host below.
        if (typeof(global::app.type.item.@this).IsAssignableFrom(t))
        {
            var entity = reader.Context.App.type.list[t];
            var kind = entity.kind.IsEmpty ? null : entity.kind.Name;
            return reader.View.Reader(entity, kind, reader.Context).Read(ref reader, kind);
        }

        // List<Data> (Parameters / Defaults) — each element a {name,type,value} through the
        // @schema:data reader over its own verbatim bytes (sign-identical to the byte path).
        if (IsListOfData(t)) return Rows(ref reader, t);

        // A nested object/collection host → recurse the same walk.
        if (Element(t) != null || t.IsClass) return Read(ref reader, t);

        // Scalar fallback: raw slot lowered to the target.
        var raw = reader.Context.Json.Entry(ref reader);
        return raw is global::app.type.item.@this iv ? iv.Clr(t) : raw;
    }

    private object? Rows<TReader>(ref TReader reader, global::System.Type listType)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var dataReader = new global::app.data.reader.@this();
        // Build the declared List-of-Data type ONCE, adding each param's own verbatim bytes (→ the
        // @schema:data reader, which owns its format) straight into it — no intermediate list copied
        // through a ctor. A plang list node adds via AddRaw; a mutable IList directly.
        if (typeof(global::app.type.item.list.@this).IsAssignableFrom(listType))
        {
            var node = (global::app.type.item.list.@this)global::System.Activator.CreateInstance(listType)!;
            reader.BeginArray();
            while (reader.NextElement()) node = node.AddRaw(dataReader.Read(reader.RawValue(), reader.View, reader.Context, reader.Source));
            reader.EndArray();
            return node;
        }
        var list = (global::System.Collections.IList)global::System.Activator.CreateInstance(listType)!;
        reader.BeginArray();
        while (reader.NextElement()) list.Add(dataReader.Read(reader.RawValue(), reader.View, reader.Context, reader.Source));
        reader.EndArray();
        return list;
    }

    // The element type of a collection host — a mutable IList<T>, or a read-only domain wrapper
    // (IReadOnlyList<T>/ICollection<T>: action.list, step.list). Not string, not List<Data>, and
    // never a plang item.@this (those own their own conversion, never reflect-as-collection).
    private global::System.Type? Element(global::System.Type t)
    {
        if (t == typeof(string) || IsListOfData(t)) return null;
        if (typeof(global::app.type.item.@this).IsAssignableFrom(t)) return null;
        global::System.Type? readOnly = null, collection = null;
        foreach (var i in t.GetInterfaces())
        {
            if (!i.IsGenericType) continue;
            var g = i.GetGenericTypeDefinition();
            if (g == typeof(global::System.Collections.Generic.IList<>)) return i.GetGenericArguments()[0];
            if (g == typeof(global::System.Collections.Generic.IReadOnlyList<>)) readOnly = i.GetGenericArguments()[0];
            else if (g == typeof(global::System.Collections.Generic.ICollection<>)) collection = i.GetGenericArguments()[0];
        }
        return readOnly ?? collection;
    }

    private bool IsListOfData(global::System.Type t)
    {
        foreach (var i in t.GetInterfaces())
            if (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(global::System.Collections.Generic.IEnumerable<>)
                && i.GetGenericArguments()[0] == typeof(global::app.data.@this))
                return true;
        return false;
    }
}
