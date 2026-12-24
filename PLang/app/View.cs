namespace app;

/// <summary>
/// What a write shows — chosen where a write starts and held by its writer. A view holds nothing: it answers which of a
/// value's members show (by their tags), and whether a value that holds variables is kept as written or used.
/// <list type="bullet">
///   <item><b>Store</b> — what plang keeps (a <c>.pr</c>, its store): the <c>[Store]</c> members, nothing masked; a value
///         kept as written (<c>%name%</c>).</item>
///   <item><b>Out</b> — the wire, what others see: the <c>[Out]</c> members, <c>[Sensitive]</c> left out,
///         <c>[Masked]</c> as <c>****</c>; a value used (rendered, resolved).</item>
///   <item><b>Use</b> — a value a step uses (hashes, signs): what Out shows, but a secret inside stops the write and
///         the error names its field; its characters are never written.</item>
///   <item><b>Send</b> — a value a step sends to a server, a file or a program: what Out shows, but a secret the step
///         names is written whole; one inside something the step names stops the write and the error names its field.</item>
///   <item><b>Debug</b> — a dump: every member, sensitive and masked ones as <c>****</c>; a value as written beside the
///         value it resolves to, with its type, or <c>not set</c>.</item>
///   <item><b>Snapshot</b> — a run's state at rest: what Store keeps, with <c>[Sensitive]</c> members left out and a
///         sensitive value written as null.</item>
/// </list>
/// A type with no Out/Store/Sensitive/Masked tag anywhere is transparent: every public member shows in Store and Out.
/// </summary>
public abstract class View
{
    /// <summary>What plang keeps.</summary>
    public static readonly View Store = new store();

    /// <summary>What crosses to others.</summary>
    public static readonly View Out = new @out();

    /// <summary>What a step uses: as Out, but a secret stops the write.</summary>
    public static readonly View Use = new use();

    /// <summary>What a step sends out of the program: as Out, but a secret the step names is its characters, and one
    /// inside something bigger stops the write.</summary>
    public static readonly View Send = new send();

    /// <summary>What goes where a secret can't stay one (an archive, a window's page, the link between two apps): as Out,
    /// but a secret stops the write, named by the step or inside something bigger, and the error says what takes one.</summary>
    internal static readonly View Bare = new bare();

    /// <summary>A dump.</summary>
    public static readonly View Debug = new debug();

    /// <summary>A run's state at rest.</summary>
    public static readonly View Snapshot = new snapshot();

    private View() { }

    /// <summary>Whether <paramref name="property"/> shows, on a type that is tag-aware (<paramref name="tagged"/>) or not.</summary>
    internal abstract bool Shows(System.Reflection.PropertyInfo property, bool tagged);

    /// <summary>Whether a shown <paramref name="property"/> writes <c>****</c> in place of its value.</summary>
    internal abstract bool Masks(System.Reflection.PropertyInfo property);

    /// <summary>A secret (a key, a password), written as this view shows it: what it says of itself.</summary>
    internal virtual void Sensitive(global::app.type.item.sensitive.@this secret, global::app.type.format.IWriter writer)
        => writer.String(secret.ToString());

    /// <summary>Whether <paramref name="slice"/>, bytes nobody has read, is written into this view as it stands; else it is
    /// read and its value writes itself. Its bytes show what they were written to show, so by default only the view they
    /// were written for takes them (the store's hold a secret's characters, which no other view shows). A type written in
    /// a view of its own (a snapshot) is written in that one, whoever the write is for.</summary>
    internal virtual System.Threading.Tasks.ValueTask<bool> Pastes(global::app.type.item.wire.@this slice, global::app.actor.context.@this context)
        => new(ReferenceEquals(slice.Type.View ?? this, slice.View));

    /// <summary>Asked of <paramref name="data"/> once, where a write of it begins, before anything in it is used: the view
    /// to write it in, or what this view doesn't take of it stops the write. By default nothing does, and it is written
    /// in this view.</summary>
    internal virtual System.Threading.Tasks.ValueTask<View> Judge(global::app.data.@this data, global::app.actor.context.@this context) => new(this);

    /// <summary>Asked of a value a record holds as a property, before it is written: by default it is taken.</summary>
    internal virtual System.Threading.Tasks.ValueTask Property(global::app.type.item.@this value, global::app.actor.context.@this context) => default;

    /// <summary>The view a step's own send of what this one writes goes in: what it writes for others is sent (a secret the
    /// step names whole), any other is itself (what plang keeps).</summary>
    internal virtual View Sent => this;

    /// <summary>The view what arrived in this one is held to its signature in: as it came, each secret by the characters
    /// that came, stopping at none. By default this one.</summary>
    internal virtual View Arrived => this;

    /// <summary>Whether this view takes all that is in <paramref name="value"/>: written once for it, and nothing
    /// written is kept. What it doesn't take stops the write (a secret, in <see cref="Use"/>).</summary>
    internal System.Threading.Tasks.ValueTask Look(global::app.type.item.@this value, global::app.actor.context.@this context)
        // the value's own write: a slice is read here, never pasted
        => value.Write((global::app.type.format.IWriter)new look(this, context));

    // What a look writes into: nothing is kept of what it is given. A value goes through it as through plang's own
    // format, with each record's properties, and a secret in it is the view's to take or stop.
    private sealed class look(View view, global::app.actor.context.@this context) : global::app.type.format.IWriter
    {
        public global::app.type.kind.@this Kind { get; } = context.App.type.list.Plang;
        public View View => view;
        public global::app.actor.context.@this Context => context;

        // Each value is read, an unread slice too. Only one written in its type's own view (a snapshot's) isn't: that view
        // leaves every secret out, and what it reads to writes itself as that slice again.
        public System.Threading.Tasks.ValueTask Write(global::app.type.item.@this value)
            => value is global::app.type.item.wire.@this slice && slice.Type.View is { } its && ReferenceEquals(its, slice.View)
                ? default : value.Write((global::app.type.format.IWriter)this);

        public async System.Threading.Tasks.ValueTask EndRecord(global::app.data.@this record)
        {
            foreach (var property in record.HasProperties ? record.Properties : [])
            {
                try { await new global::app.data.@this("", global::app.type.item.@this.Create(property.Value, context), context: context).Output(this); }
                catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under($"!{property.Key}"); }
            }
            if (record.HasProperty) await record.Property.Output(this);
        }

        // How many levels in it is. A write recurses per level, so one that never ends is stopped before the stack is
        // gone: far deeper than a value any format writes.
        private int _depth;
        private const int Deepest = 1000;

        private void Deeper()
        {
            if (++_depth > Deepest)
                throw new global::app.error.AppException(new global::app.error.@this(
                    $"a value nested deeper than {Deepest} levels can't be written", "ValueTooDeep", 400));
        }

        public void BeginArray(int count) => Deeper();
        public void EndArray() => _depth--;
        public void BeginObject() => Deeper();
        public void EndObject() => _depth--;

        public void Name(string name) { }
        public void Null() { }
        public void Bool(bool value) { }
        public void Int(int value) { }
        public void Long(long value) { }
        public void Float(float value) { }
        public void Double(double value) { }
        public void Decimal(decimal value) { }
        public void String(string value) { }
        public void DateTime(System.DateTime value) { }
        public void DateTimeOffset(System.DateTimeOffset value) { }
        public void TimeSpan(System.TimeSpan value) { }
        public void Guid(System.Guid value) { }
        public void Enum(System.Enum value) { }
        public void Bytes(byte[] value, global::app.type.kind.@this kind) { }
        public void Value(object? normalized) { }
    }

    /// <summary>What <paramref name="data"/> holds as text, for a place that takes only text (a url, a header, a program's
    /// argument): what its value says, and a secret as this view writes one. One inside it stops; null when it holds
    /// nothing.</summary>
    internal async System.Threading.Tasks.ValueTask<string?> Text(global::app.data.@this data, global::app.actor.context.@this context)
    {
        var view = await Judge(data, context);
        var value = await data.Value();
        if (data.Error is { } failed) throw new global::app.error.AppException(failed);
        // a value .NET has a form for says it as .NET does (True, 1.234); any other says its own letters
        var lowered = value?.Clr<object>();
        if (lowered is not global::app.type.item.@this item) return lowered?.ToString();
        return await view.Secret(item, context) ?? await item.Letters(context);
    }

    /// <summary><paramref name="value"/> as this view writes it, when it is a secret itself (its characters in a send,
    /// **** where it is shown); null for any other value.</summary>
    internal async System.Threading.Tasks.ValueTask<string?> Secret(global::app.type.item.@this value, global::app.actor.context.@this context)
    {
        try { await value.Letters(context); return null; }
        catch (global::app.type.item.sensitive.InsideException secret) when (secret.IsWhole) { }
        // one that holds a secret, or can't be read, is none itself
        catch (global::app.error.AppException) { return null; }
        using var stream = new System.IO.MemoryStream();
        await value.Output(new global::app.type.item.text.Writer(stream, System.Text.Encoding.UTF8,
            (await context.Setting.Get<global::app.setting.@this>()).Culture, this, context));
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>The name <paramref name="data"/> shows under in this view, or none: a Data's name is plang's own store's
    /// (a server's binding label is not API surface).</summary>
    internal virtual string? Name(global::app.data.@this data) => null;

    /// <summary>Whether <paramref name="type"/> declares what it shows in this view: any wire tag, or (in a dump) a
    /// <c>[Debug]</c> member.</summary>
    internal virtual bool Declares(System.Type type) => Tagged(type);

    /// <summary>A value of plang's own assembly that declares nothing to show: on the wire and in the store it is not
    /// meant to be written, and refuses, naming it.</summary>
    internal virtual void Undeclared(object value, global::app.type.format.IWriter writer)
        => throw new global::app.data.OutputException(
            $"'{value.GetType().FullName}' has no wire contract — it declares no [Out]/[Store] face and is "
            + "not meant to cross the wire. Write what you actually meant to write, or tag the type.",
            "NoWireContract");

    /// <summary>A shown member whose getter threw: the write fails, naming it.</summary>
    internal virtual System.Threading.Tasks.ValueTask Unread(global::app.type.item.kind.reflection.Tagged.Entry member,
        System.Exception thrown, global::app.type.format.IWriter writer)
        => throw new global::app.data.OutputException(
            $"Output failed reading {member.Property.DeclaringType?.Name}.{member.Property.Name}: {thrown.Message}", "OutputGetterThrew", thrown);

    /// <summary>A Data written in this view: its record around its value (its error, when it failed). One whose value holds
    /// variables (a template, a reference) is this view's to write — kept as written, or used. <paramref name="layer"/>:
    /// the Data begins a layer of plang's own format.</summary>
    internal async System.Threading.Tasks.ValueTask Write(global::app.data.@this data, global::app.type.format.IWriter writer, bool layer)
    {
        if (data.Error == null && data.HasVariable)
        {
            await Template(data, writer, layer);
            return;
        }
        await Record(data, writer, layer);
    }

    /// <summary>What a list or a dict holds, written as its entry: the Data; one that is null and says nothing more is
    /// null, since a record with no type would read back as a dict of its own.</summary>
    internal virtual System.Threading.Tasks.ValueTask Entry(global::app.data.@this data, global::app.type.format.IWriter writer)
    {
        if (data.Error != null || data.HasProperties || data.HasProperty || !data.Peek().IsNull || data.Type is { IsNull: false })
            return Write(data, writer, layer: false);
        writer.Null();
        return default;
    }

    /// <summary>A Data that holds no variables, in this view: its record around its value (its error, when it failed).</summary>
    private protected virtual async System.Threading.Tasks.ValueTask Record(global::app.data.@this data, global::app.type.format.IWriter writer, bool layer)
    {
        await writer.BeginRecord(data, layer);
        await ((global::app.type.item.@this?)data.Error ?? data.Peek()).Output(writer);
        await writer.EndRecord(data);
    }

    /// <summary>A value written in this view, with no Data around it (a property row's value); one that holds variables
    /// is this view's to write — kept as written, or used.</summary>
    internal System.Threading.Tasks.ValueTask Write(global::app.type.item.@this value, global::app.type.format.IWriter writer)
        => value.HasVariable ? Template(value, writer) : value.Output(writer);

    /// <summary>A Data whose value holds variables, in this view: its record around its value as this view takes it.</summary>
    private protected virtual async System.Threading.Tasks.ValueTask Template(global::app.data.@this data, global::app.type.format.IWriter writer, bool layer)
    {
        await writer.BeginRecord(data, layer);
        await Template(data.Peek(), writer);
        await writer.EndRecord(data);
    }

    /// <summary>A value that holds variables, in this view: kept as written, used, or both in a dump.</summary>
    private protected abstract System.Threading.Tasks.ValueTask Template(global::app.type.item.@this value, global::app.type.format.IWriter writer);

    /// <summary>The variables a value kept as written names, as a member of the object its row is closing: plang's own
    /// store writes them (a <c>.pr</c> row's <c>variable</c>, parsed once at build); no other view shows them.</summary>
    internal virtual System.Threading.Tasks.ValueTask Variables(global::app.type.item.@this value, global::app.type.format.IWriter writer)
        => default;


    /// <summary>The Data as this view takes it: what it writes, settled once — a reference a copy of the Data it names,
    /// a template its render, a name that reads nothing the error. A Data that is a failure is taken as it is: the
    /// failure is what it carries. plang's own store keeps it as written.</summary>
    internal virtual async System.Threading.Tasks.ValueTask<global::app.data.@this> Settle(global::app.data.@this data)
    {
        if (!data.Success) return data;
        // what the Data settles to — a reference the Data it names, a template its render; not initialized when a
        // name it names holds nothing, which is the write's error
        var answer = await data.Settle();
        if (!answer.IsInitialized || !answer.Success)
            throw new global::app.error.AppException(answer.Error ?? new global::app.error.VariableNotFound(data.Name));
        return answer;
    }

    /// <summary>Whether <paramref name="type"/> carries any wire tag (Out, Store, Snapshot, Sensitive, Masked): a
    /// deliberate host whose members are a contract. A type with none is transparent. A tagged member counts whether
    /// plang can see it or not.</summary>
    internal bool Tagged(System.Type type)
        => type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Any(p => Is<OutAttribute>(p) || Is<StoreAttribute>(p) || Is<SnapshotAttribute>(p) || Is<SensitiveAttribute>(p) || Is<MaskedAttribute>(p));

    /// <summary>The reader a value of <paramref name="type"/> (its kind <paramref name="kind"/>) is read by in this view:
    /// the one it registers (<see cref="Registered"/>), else as a record its type makes itself from.</summary>
    internal global::app.type.reader.ITypeReader Reader(global::app.type.@this type, string? kind,
        global::app.actor.context.@this context)
        => Registered(type, kind, context) ?? context.App.type.list.Reader.Reader(type.Name, kind, context);

    // The reader a value of `type` registers in this view: this view's (a goal's in the snapshot, from its key), else
    // its own; none when it registers neither.
    private global::app.type.reader.ITypeReader? Registered(global::app.type.@this type, string? kind,
        global::app.actor.context.@this context)
        => context.App.type.list.Reader.Typed(type.Name, kind, this) ?? context.App.type.list.Reader.Registered(type.Name, kind, context);

    /// <summary>A member of <paramref name="type"/> made from <paramref name="slot"/>, the value a record holds for it, in
    /// this view: a type that registers a reader (this view's, as a goal in the snapshot reads from its key, or its own,
    /// as an error does) is read by it, as a <c>.pr</c> slot is read; a type that registers none is born from the slot
    /// by its own birth (a record's properties from what they wrote). A record with no value for it gives none.</summary>
    internal global::app.type.item.@this? Make(global::app.type.@this type, global::app.type.item.@this? slot,
        global::app.actor.context.@this context)
    {
        if (slot == null) return null;
        var kind = type.kind.IsEmpty ? null : type.kind.Name;
        // a slot still unread (its text) that reads as a value of the type is that value
        if (slot is global::app.type.item.source source && type.ClrType is { } clr
            && clr.IsAssignableFrom(source.Type.ClrType) && source.Read(context) is { } value && clr.IsInstanceOfType(value))
            return value;
        if (Registered(type, kind, context) is { } reader)
            return slot.Read(reader, kind, context, this) as global::app.type.item.@this;
        // a birth that declines says why, as a read that can't make it does
        var data = new global::app.data.@this("", context: context);
        return type.Make(slot, data) ?? throw new global::app.error.AppException(data.Error
            ?? new global::app.error.@this($"a {type.Name} is not made from a {slot.Type.Name}", "CreateItemDeclined", 400));
    }

    /// <summary>What a value of <paramref name="type"/>, as <paramref name="raw"/> holds it, needs loaded before it is
    /// read in this view — the async half a sync reader can't do. By default nothing.</summary>
    internal virtual System.Threading.Tasks.Task<global::app.data.@this> Load(global::app.type.@this type, string raw,
        global::app.actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult(context.Ok());

    /// <summary><paramref name="value"/> written in this view — every value's write comes through here
    /// (<c>item.Output</c>): by default the value writes itself, its own look for the writer.</summary>
    internal virtual System.Threading.Tasks.ValueTask Output(global::app.type.item.@this value, global::app.type.format.IWriter writer)
        => writer.Write(value);

    /// <summary><paramref name="value"/> written as <paramref name="member"/>'s, by the value's walk over its host's tagged
    /// members: by default as it writes anywhere.</summary>
    internal virtual System.Threading.Tasks.ValueTask Member(global::app.type.item.kind.reflection.Tagged.Entry member,
        global::app.type.item.@this value, global::app.type.format.IWriter writer)
        => value.Output(writer);

    private protected bool Is<TAttribute>(System.Reflection.PropertyInfo property) where TAttribute : System.Attribute
        => property.IsDefined(typeof(TAttribute), inherit: false);

    // [JsonIgnore] keeps a runtime-graph member (a path's goal call, a context) out of a store and a dump unless an
    // explicit [Out] or [Store] opts it back in.
    private protected bool IsIgnored(System.Reflection.PropertyInfo property)
        => Is<System.Text.Json.Serialization.JsonIgnoreAttribute>(property) && !Is<OutAttribute>(property) && !Is<StoreAttribute>(property);

    private class store : View
    {
        internal override bool Shows(System.Reflection.PropertyInfo property, bool tagged)
            => !IsIgnored(property) && (!tagged || Is<StoreAttribute>(property));

        // nothing is hidden from plang's own store
        internal override bool Masks(System.Reflection.PropertyInfo property) => false;

        internal override void Sensitive(global::app.type.item.sensitive.@this secret, global::app.type.format.IWriter writer)
            => writer.String(secret.Characters);

        internal override string? Name(global::app.data.@this data) => data.Name;

        private protected override System.Threading.Tasks.ValueTask Template(global::app.type.item.@this value, global::app.type.format.IWriter writer)
            => value.Output(writer);   // the value as written: a template's text, a reference's name, as the step gave them

        // plang's own store keeps a Data as written: its references and templates with the variables they name
        internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Settle(global::app.data.@this data) => new(data);

        // a value kept as written names its variables beside it, so reading it back never parses
        internal override async System.Threading.Tasks.ValueTask Variables(global::app.type.item.@this value, global::app.type.format.IWriter writer)
        {
            if (!value.HasVariable) return;
            writer.Name("variable");
            await new global::app.type.item.variable.serializer.Entry().Write(writer, value.Variable);
        }

        public override string ToString() => "Store";
    }

    // what store keeps, but never a secret: a [Sensitive] member is left out and a sensitive value is null, so a resumed
    // run asks again rather than going on with a fake value
    private sealed class snapshot : store
    {
        // a type that chooses what this view shows of it ([Snapshot]) shows only that; any other shows what store
        // keeps, never a secret
        internal override bool Shows(System.Reflection.PropertyInfo property, bool tagged)
            => Chooses(property.ReflectedType!) ? Is<SnapshotAttribute>(property)
                : !Is<SensitiveAttribute>(property) && base.Shows(property, tagged);

        // a value that something finds (an actor, the app) points where it is met: its key; any other is written whole
        internal override async System.Threading.Tasks.ValueTask Output(global::app.type.item.@this value, global::app.type.format.IWriter writer)
        {
            if (await value.Key(writer.Context) is { } key) await key.Output(writer);
            else await Whole(value, writer);
        }

        // a row whose token already says its type is that token alone, read back as the same value; one that says more than its token (a kind, a template,
        // properties, a signature, an error, a typed null) and the signed layer keep their record
        // — whatever holds it (the value itself, or the value as it was written, unread)
        private protected override System.Threading.Tasks.ValueTask Record(global::app.data.@this data, global::app.type.format.IWriter writer, bool layer)
            => !layer && data.Error == null && data.Signature == null && !data.HasProperty && !data.HasProperties
               && data.Type is { Template: null, IsToken: true } type && type.kind.IsEmpty
               && data.Peek() is { IsNull: false } value && value.Type.Name == type.Name && value.Type.kind.IsEmpty
                ? value.Output(writer)
                : base.Record(data, writer, layer);

        // a [Snapshot] member is where its value lives: the value is written whole there, never its key; one whose class
        // isn't the member's type carries its type, as a list's row does, so it reads back as what it is (a frame below
        // its caller) — unless the type's own reader makes what it is from what it wrote (an action from its key, a path
        // from its location). A CLR member (a step's index) holds a value lifted to plang, of no class of its own.
        internal override async System.Threading.Tasks.ValueTask Member(global::app.type.item.kind.reflection.Tagged.Entry member,
            global::app.type.item.@this value, global::app.type.format.IWriter writer)
        {
            var type = System.Nullable.GetUnderlyingType(member.Property.PropertyType) ?? member.Property.PropertyType;
            if (!Is<SnapshotAttribute>(member.Property)) await value.Output(writer);
            else if (type != value.GetType() && type.IsInstanceOfType(value)
                     && Registered(writer.Context.App.type.list[type], null, writer.Context) == null)
                await new global::app.data.@this("", value, context: writer.Context).Output(writer);
            else
                await Whole(value, writer);
        }

        // a value whose type chooses what this view shows writes those members, whatever its own look; any other
        // writes itself
        private System.Threading.Tasks.ValueTask Whole(global::app.type.item.@this value, global::app.type.format.IWriter writer)
            => Chooses(value.GetType()) ? value.Members(writer) : writer.Write(value);

        // a value whose members this view shows may hold a key that names a location (a goal's): each location is
        // loaded by its owner's type first, so the key's own read finds what it names without waiting.
        internal override async System.Threading.Tasks.Task<global::app.data.@this> Load(global::app.type.@this type, string raw,
            global::app.actor.context.@this context)
        {
            if (type.ClrType is not { } clr) return await base.Load(type, raw, context);
            using var key = System.Text.Json.JsonDocument.Parse(raw);
            return await Load(clr, key.RootElement, context);
        }

        // the walk over a saved record of `clr`, as it is written (nothing is read before it is loaded): a member whose
        // type chooses what this view shows, in turn (a step's goal), by its declared type, a location loaded by the type
        // that owns it — the goal list holds what it loaded, so a location named twice is read once — and any other
        // member by what it says it is
        private async System.Threading.Tasks.Task<global::app.data.@this> Load(System.Type clr, System.Text.Json.JsonElement key,
            global::app.actor.context.@this context)
        {
            if (key.ValueKind != System.Text.Json.JsonValueKind.Object) return context.Ok();
            var types = context.App.type.list;
            foreach (var entry in global::app.type.item.kind.reflection.Tagged.PropertiesFor(clr, this))
            {
                if (!key.TryGetProperty(entry.WireName, out var member)) continue;
                var type = System.Nullable.GetUnderlyingType(entry.Property.PropertyType) ?? entry.Property.PropertyType;
                // a member written with its own type (a frame below its caller's) is walked by what it says it is
                var loaded = Row(member, context) != null ? await Walk(member, context)
                    : Chooses(type) ? await Load(type, member, context)
                    : Chooses(clr) && typeof(global::app.type.item.path.@this).IsAssignableFrom(type)
                      && member.ValueKind == System.Text.Json.JsonValueKind.String
                        ? await types[clr].Load(global::app.type.item.path.@this.Resolve(member.GetString()!, context), context.App)
                        : await Walk(member, context);
                if (!loaded.Success) return loaded;
            }
            return context.Ok();
        }

        // a saved value by what it says it is: a Data row (the json serializer's own read, its value left unread) by its
        // type — one whose type chooses what this view shows loaded as its members, any other walked into — and any
        // other object or array walked into
        private async System.Threading.Tasks.Task<global::app.data.@this> Walk(System.Text.Json.JsonElement element,
            global::app.actor.context.@this context)
        {
            switch (element.ValueKind)
            {
                case System.Text.Json.JsonValueKind.Object:
                    if (Row(element, context) is { } row)
                    {
                        // only a row whose value is still its json can name a location; a text's characters are no json
                        if (row.Peek() is not global::app.type.item.wire.@this { Raw: string written }) return context.Ok();
                        using var value = System.Text.Json.JsonDocument.Parse(written);
                        return row.Type?.ClrType is { } clr && Chooses(clr)
                            ? await Load(clr, value.RootElement, context)
                            : await Walk(value.RootElement, context);
                    }
                    foreach (var member in element.EnumerateObject())
                        if (await Walk(member.Value, context) is { Success: false } failed) return failed;
                    return context.Ok();
                case System.Text.Json.JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                        if (await Walk(item, context) is { Success: false } failed) return failed;
                    return context.Ok();
                default:
                    return context.Ok();
            }
        }

        // The Data row a saved object is (the json serializer's own read, its value left unread); null for one that isn't.
        private global::app.data.@this? Row(System.Text.Json.JsonElement element, global::app.actor.context.@this context)
            => element.ValueKind != System.Text.Json.JsonValueKind.Object ? null
                : context.Json.Typed(System.Text.Encoding.UTF8.GetBytes(element.GetRawText()), this);

        // Whether a type chooses what this view shows of it (any [Snapshot] member): read once per type.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<System.Type, bool> _chooses = new();
        private bool Chooses(System.Type type)
            => _chooses.GetOrAdd(type, t => t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Any(Is<SnapshotAttribute>));

        internal override void Sensitive(global::app.type.item.sensitive.@this secret, global::app.type.format.IWriter writer)
            => writer.Null();

        // a Data is named by where it is held (an entry's key): the name a reader gives it after (the variable it is read
        // into) is no part of what was signed
        internal override string? Name(global::app.data.@this data) => null;

        public override string ToString() => "Snapshot";
    }

    private class @out : View
    {
        // a sensitive member never leaves
        internal override bool Shows(System.Reflection.PropertyInfo property, bool tagged)
            => !Is<SensitiveAttribute>(property) && (!tagged || Is<OutAttribute>(property));

        internal override bool Masks(System.Reflection.PropertyInfo property)
            => Is<SensitiveAttribute>(property) || Is<MaskedAttribute>(property);

        // Bytes written for others are pasted when no secret's characters are in them (another plang may have sent one);
        // else they are read, and the value shows the mask. Ones that can't be read can't be judged: the write's error.
        internal override async System.Threading.Tasks.ValueTask<bool> Pastes(global::app.type.item.wire.@this slice, global::app.actor.context.@this context)
        {
            if (!await base.Pastes(slice, context)) return false;
            // a snapshot's leave every secret out
            if (!ReferenceEquals(slice.View, Out)) return true;
            try { await Use.Look(slice, context); }
            catch (global::app.type.item.sensitive.InsideException) { return false; }
            return true;
        }

        internal override View Sent => Send;

        // shown as the mask, a secret changed on the way would hash as the one sent
        internal override View Arrived => new whole();

        // How deep a write of values that name each other has gone, on this flow: using one can cycle (a=%b%, b=%a%), and
        // the cycle fails typed, not by stack overflow.
        private readonly System.Threading.AsyncLocal<int> _depth = new();
        private const int Deepest = 50;

        // a reference is the entry the Data it names is
        internal override async System.Threading.Tasks.ValueTask Entry(global::app.data.@this data, global::app.type.format.IWriter writer)
            => await base.Entry(data.IsVariable && await Settle(data) is var named && named.Peek().IsNull ? named : data, writer);

        // used: a reference writes the Data it names, a template its render — each opened, as writing out is a use
        private protected override async System.Threading.Tasks.ValueTask Template(global::app.data.@this data, global::app.type.format.IWriter writer, bool layer)
        {
            if (_depth.Value++ > Deepest)
            {
                _depth.Value = 0;
                throw new global::app.error.AppException($"self-referential variable '{data.Name}' on output", "OutputSelfReference", 500);
            }
            try
            {
                var record = await Settle(data);
                await writer.BeginRecord(record, layer);
                await (await Open(record, writer)).Output(writer);
                await writer.EndRecord(record);
            }
            finally { _depth.Value--; }
        }

        private protected override async System.Threading.Tasks.ValueTask Template(global::app.type.item.@this value, global::app.type.format.IWriter writer)
            => await (await Open(await Settle(new global::app.data.@this("", value, context: writer.Context)), writer)).Output(writer);

        // what the Data holds, opened to be written out (a reference's content sampled), never read: the value writes
        // itself as it is; a value that fails to open is the write's error
        private async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Open(global::app.data.@this data,
            global::app.type.format.IWriter writer)
        {
            if (!data.Success) throw new global::app.error.AppException(data.Error!);
            var value = data.Peek();
            if (await value.Open(writer.Context) is { } error) throw new global::app.error.AppException(error);
            return value;
        }

        public override string ToString() => "Out";
    }

    // what Out writes, byte for byte, for a value with no secret in it; one with a secret is not written
    private class use : @out
    {
        internal override void Sensitive(global::app.type.item.sensitive.@this secret, global::app.type.format.IWriter writer)
            => throw new global::app.type.item.sensitive.InsideException();

        // Out's bytes are this view's too, once looked into: a secret met in them stops the write
        internal override async System.Threading.Tasks.ValueTask<bool> Pastes(global::app.type.item.wire.@this slice, global::app.actor.context.@this context)
        {
            if (!ReferenceEquals(slice.Type.View ?? Out, slice.View)) return false;
            // a snapshot's leave every secret out
            if (ReferenceEquals(slice.View, Out)) await Look(slice, context);
            return true;
        }

        public override string ToString() => "Use";
    }

    // what Out writes, and stops at every secret, as Use does: a format that never asks for the value to be judged sends
    // none. Judged, the value is written with each secret the step named whole.
    private class send : use
    {
        // a value that was judged is written in this one
        private readonly View _named = new named();

        private protected virtual View Judged => _named;

        // What the step wrote names its variables: each may be a secret itself, and none may hold one. A Data naming none
        // is one value, judged the same.
        internal override async System.Threading.Tasks.ValueTask<View> Judge(global::app.data.@this data, global::app.actor.context.@this context)
        {
            if (!data.Success) return this;
            var judged = Judged;
            // held as it is, never opened: bytes nobody has read stay the bytes that are sent
            if (!data.HasVariable) await Named(data.Peek(), data.Name, context);
            else foreach (var variable in data.Peek().Variable)
            {
                // one that isn't there, or can't be read, is the write's own error: it wasn't judged, so no secret goes
                var held = await (await variable.Start(context)).Settle();
                if (!held.Success || await held.Peek().Open(context) != null) judged = this;
                else await Named(held.Peek(), variable.Name, context);
            }
            return judged;
        }

        // a value the step names: the secret itself, or one with no secret in it
        private async System.Threading.Tasks.ValueTask Named(global::app.type.item.@this value, string name, global::app.actor.context.@this context)
        {
            try { await Use.Look(value, context); }
            catch (global::app.type.item.sensitive.InsideException secret) { Met(secret, name); }
        }

        // a secret in what <paramref name="name"/> names: itself is taken, one inside it stops
        private protected virtual void Met(global::app.type.item.sensitive.InsideException secret, string name)
        {
            if (!secret.IsWhole) throw secret.Of(name);
        }

        public override string ToString() => "Send";
    }

    // what Send judges, and takes no secret of: written in this view, one the judging can't see stops the write too
    private sealed class bare : send
    {
        private protected override View Judged => this;

        private protected override void Met(global::app.type.item.sensitive.InsideException secret, string name)
        {
            var named = secret.IsWhole && name.Length > 0 ? secret.Under(name) : secret.Of(name);
            throw new global::app.error.AppException(new global::app.error.@this(
                $"{(named.IsWhole ? "the value" : named.Path)} is a secret, and it would be plain text where this goes: "
                + "a request, a file and a program take a secret", secret.Error.Key, secret.Error.Status) { list = [secret.Error] });
        }

        public override string ToString() => "Bare";
    }

    // what Out writes, with each secret as its characters are, a hidden one's too, and nothing stopping the write: a
    // message is hashed in it where it arrives, as it came
    private class whole : @out
    {
        internal override void Sensitive(global::app.type.item.sensitive.@this secret, global::app.type.format.IWriter writer)
            => writer.String(secret.Characters);

        // Out's bytes hold their secrets' characters, or what the sender showed
        internal override System.Threading.Tasks.ValueTask<bool> Pastes(global::app.type.item.wire.@this slice, global::app.actor.context.@this context)
            => new(ReferenceEquals(slice.Type.View ?? Out, slice.View));

        public override string ToString() => "whole";
    }

    // a value Send judged: each secret in it is one the step named, and goes whole; a hidden one is none to send
    private sealed class named : whole
    {
        internal override void Sensitive(global::app.type.item.sensitive.@this secret, global::app.type.format.IWriter writer)
            => writer.String(secret.Whole);

        // nobody names a property of what is sent: a secret there is inside it
        internal override System.Threading.Tasks.ValueTask Property(global::app.type.item.@this value, global::app.actor.context.@this context)
            => Use.Look(value, context);

        public override string ToString() => "Send";
    }

    private sealed class debug : View
    {
        // a tagged type shows its tagged members (what crosses, what is kept, what only a dump shows); an untagged one
        // is transparent
        internal override bool Shows(System.Reflection.PropertyInfo property, bool tagged)
            => !IsIgnored(property) && (!tagged || Is<OutAttribute>(property) || Is<StoreAttribute>(property)
                || Is<DebugAttribute>(property) || Is<SensitiveAttribute>(property) || Is<MaskedAttribute>(property));

        // a dump tells "not set" from "set but hidden": it never unmasks
        internal override bool Masks(System.Reflection.PropertyInfo property)
            => Is<SensitiveAttribute>(property) || Is<MaskedAttribute>(property);

        internal override bool Declares(System.Type type)
            => Tagged(type) || type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Any(Is<DebugAttribute>);

        // a dump never throws: what declares nothing is written by its name, never walked
        internal override void Undeclared(object value, global::app.type.format.IWriter writer)
            => writer.String(value.ToString() ?? value.GetType().Name);

        // a member that fails to read shows its error: a dump never ends on one
        internal override async System.Threading.Tasks.ValueTask Unread(global::app.type.item.kind.reflection.Tagged.Entry member,
            System.Exception thrown, global::app.type.format.IWriter writer)
        {
            writer.Name(member.WireName);
            await global::app.error.@this.FromException(thrown).Output(writer);
        }

        // The resolved values each dump (its writer) is writing now, by reference: held weakly by the writer, so a dump
        // that ends leaves on its own.
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<global::app.type.format.IWriter,
            System.Collections.Generic.HashSet<global::app.type.item.@this>> _writing = new();

        // as written, and beside it what it resolves to with its type; that it is not set, when a name it names reads
        // nothing; or the error it resolves to, as itself
        private protected override async System.Threading.Tasks.ValueTask Template(global::app.type.item.@this value, global::app.type.format.IWriter writer)
        {
            writer.BeginObject();
            writer.Name("written");
            await value.Output(writer);
            // a dump never ends the program it watches: a failure to resolve is shown, never thrown
            global::app.data.@this used;
            try { used = await new global::app.data.@this("", value, context: writer.Context).Settle(); }
            catch (global::app.error.AppException failed) { used = writer.Context.Error(failed.Error); }
            // a name that reads nothing: the miss, or the error its own status calls not found
            var unread = !used.IsInitialized || used.Error is { Status.IsNotFound: true };
            if (unread)
            {
                writer.Name("value");
                writer.String("not set");
            }
            else if (used.Error is { } error)
            {
                writer.Name("error");
                await error.Output(writer);
            }
            else
            {
                var resolved = await used.Value();
                writer.Name("value");
                // what a value inside a dump resolves to can be the structure the dump is in (a goal whose action reads
                // %!data%, while %!data% holds that goal): one this dump is already writing is named, never walked again
                var writing = _writing.GetValue(writer, _ => new(System.Collections.Generic.ReferenceEqualityComparer.Instance));
                if (!writing.Add(resolved)) writer.String(resolved.ToString() ?? resolved.Type.Name);
                else
                {
                    try { await resolved.Output(writer); }
                    finally { writing.Remove(resolved); }
                }
                // the type as the format writes one (text its word, json and plang its identity)
                writer.Name("type");
                await resolved.Type.Output(writer);
            }
            writer.EndObject();
        }

        public override string ToString() => "Debug";
    }
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class StoreAttribute : Attribute { }

/// <summary>Marks what the snapshot view shows of a value: a type that tags any member is written in a snapshot by those
/// members alone, and read back from them — a goal by its name, its .pr and hash, which find it again; the app by its
/// properties, its code and its actors. A type that tags none shows what the store keeps, never a secret.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SnapshotAttribute : Attribute { }

/// <summary>Catalog visibility for the builder LLM. On a method it marks a member that needs the
/// asker's context (one <c>actor.context.@this</c> parameter) — listed as a field like a property, and read
/// like one: navigation (<c>%!app.name%</c>) calls it with the asker's context. So such a method must be a fact
/// about its owner, with no effects — a read may call it any number of times.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method)]
public sealed class LlmBuilderAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class DebugAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property)]
public sealed class DefaultAttribute : Attribute { }

/// <summary>
/// Marks properties that should be serialized when Data leaves the system (transport/wire outbound).
/// Used for transport metadata like Signature.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class OutAttribute : Attribute { }

/// <summary>
/// Marks properties that should be deserialized when Data arrives from the wire (transport inbound).
/// Used for transport metadata like Signature that needs to round-trip.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class InAttribute : Attribute { }

/// <summary>
/// Marks properties that contain sensitive data (e.g., private keys).
/// Left out of what crosses to others (Out); kept whole in plang's own store (Store); masked in a dump (Debug).
/// Does NOT block code-level access.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SensitiveAttribute : Attribute { }

/// <summary>
/// Marks a property that ships on the wire with its name visible but its value replaced
/// by the literal string "****". Distinct from <see cref="SensitiveAttribute"/> (which
/// excludes the property entirely). Canonical use: <c>setting.value</c> — receivers know
/// the setting is configured without seeing the secret.
/// Combines with <see cref="OutAttribute"/>; honored in both Out and Debug views.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class MaskedAttribute : Attribute { }
