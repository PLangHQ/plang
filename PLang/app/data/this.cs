using System.Text.Json;
using System.Text.Json.Serialization;
using Force.DeepCloner;
using app.Attributes;
using app;
using app.error;
using app.actor.context;
using app.Utils;

namespace app.data;

using type = global::app.type.@this;

/// <summary>
/// Wraps a variable value in App with metadata.
/// Name is the variable/parameter name, Value is the data accessed via %name%.
/// Also serves as the universal result type (replaces Return).
/// Partial class — split by concern: data.cs (core), data.Result.cs, data.Navigation.cs, data.Transport.cs.
/// </summary>
// A Data writes itself via Data.Output (value-owns-serialization) and reads through a context-ful
// Wire registered in options (Wire.ReadOptions / the channel). There is NO context-less default
// converter — every path that touches a Data carries context; born-with-context, no fail-open.
public partial class @this
{
    // THE value — the typed instance. It IS the value; Data never looks inside
    // it, never asks what type it holds, has no special cases for any type.
    // NEVER C# null: an empty slot holds the app's null (null.@this), so no
    // consumer ever null-checks the value slot. What a value needs beside
    // itself (raw source form, descriptor, lazy factory) lives ON the instance:
    // a file holds its own bytes, a source its declared {type, kind}, a
    // computed its factory.
    private protected global::app.type.item.@this _item;
    private protected actor.context.@this _context;

    /// <summary>What a Data holds when nothing is in it — its app's null, as its context's types make it; what a
    /// value's door answers for this Data when it fails (the error rides this Data).</summary>
    internal global::app.type.item.@this Empty => _context.App.type.list["null"].Empty(_context);

    /// <summary>
    /// Wire marker. Every Data written to the application/plang wire carries
    /// <c>"@schema":"data"</c> — the language-agnostic signal that a JSON object IS a
    /// Data, not a user map that happens to share key names. The read side recognizes
    /// a Data strictly by this marker, never by sniffing value/type/name shape. The
    /// <c>@</c> sigil (JSON-LD convention) marks it reserved so a user map never
    /// collides; the value <c>data</c> names this format (a future schema could name
    /// another). Not a property of Data — pure wire identity, written by the wire
    /// writers and read by the recognizers.
    /// </summary>
    public const string WireSchema = "@schema";
    /// <summary>The <see cref="WireSchema"/> value that identifies a Data.</summary>
    public const string WireSchemaData = "data";

    [JsonPropertyName("name")]
    public string Name { get; set; }

    // Context rides the Data, not the value. An item stores no context; when it
    // needs one, the Data that holds it passes its own.
    [JsonIgnore]
    public actor.context.@this Context
    {
        // Born-with-context: _context is set at construction on every birth.
        // No fallback to the item's context — a null here is a bug to fix at the caller,
        // not a state to paper over. Items hold no context, so nothing is pushed down.
        get => _context;
    }

    /// <summary>
    /// Convert this value into another kind — the OUTBOUND kind owns it (<c>dict</c> builds
    /// itself from json, <c>audio</c> from text). Value-facing: everything at an action
    /// boundary is a <c>Data</c>, which carries its own context, so no context param. The
    /// target kind returns the built value or an error <c>Data</c> when this source can't
    /// become it.
    /// </summary>
    public global::System.Threading.Tasks.ValueTask<@this> Convert(global::app.type.kind.@this to)
        => to.Convert(this, _context);

    /// <summary>
    /// The signature this Data arrived in — who signed it, read as <c>%x!signature.identity%</c>. Null for a
    /// Data born here. Never written by <see cref="Output"/>: a forwarded Data does not carry its old signer,
    /// and a re-sign does not hash it. The read that brought it checked it before it answered; a change to the Data
    /// drops it.
    /// </summary>
    [JsonIgnore]
    [LlmIgnore]
    public global::app.type.item.signature.@this? Signature { get => _signature; internal set => _signature = value; }
    private global::app.type.item.signature.@this? _signature;

    /// <summary>This binding takes what a read of its value came with: the read's result (a read that succeeds clears the
    /// last read's failure), the layer it was verified in, its properties, what a program added to it, and the value it
    /// narrowed to, by the rule its own open keeps one (<see cref="Value()"/>). Asked by content opening (the read and its
    /// layer arrive together) and by a variable's use, which reads its binding through a Data of its own.</summary>
    internal void Carry(@this read)
    {
        Error = read.Error;
        if (read.Signature is { } signature) _signature = signature;
        if (read.Carried is { } carried) Attachment = carried;
        Keep(read._item);
    }

    /// <summary>Where this Data sits under its parents (<c>config.items[0]</c>) — its navigation's own bookkeeping,
    /// never a plang fact: <c>!path</c> is a reference's location.</summary>
    [JsonIgnore]
    internal string Path { get; }

    [JsonIgnore]
    [LlmIgnore]
    public @this? Parent { get; }

    [JsonIgnore]
    public bool IsInitialized { get; protected set; }

    /// <summary>
    /// True when the value IS a single live <c>%variable%</c> reference (a
    /// stamped template whose whole text is one ref). Build-time validation
    /// skips such values — they resolve at runtime. Stamp-based: an unstamped
    /// "%x%" is literal text, not a reference. Delegates to the item, so BOTH
    /// reference forms answer true: a bare name-slot <c>variable</c> AND a
    /// full-match <c>%ref%</c> source.
    /// </summary>
    [JsonIgnore]
    public bool IsVariable => _item.IsVariable;

    /// <summary>The Data this value is: a reference (<see cref="IsVariable"/>, <c>%!data%</c>) answers the Data it
    /// names — the lazy name-hop, the reference carrier resolving its own name — and any other value answers
    /// itself. The value door is never opened, so a pending read stays unread.</summary>
    public async System.Threading.Tasks.ValueTask<@this> Follow(actor.context.@this ctx)
        => IsVariable && await _item.Get(ctx) is { } named ? named : this;

    /// <summary>This Data settled for <paramref name="view"/> — the view decides: plang's own store keeps it as written; a
    /// view that crosses (Out) or dumps (Debug) uses it, a reference a copy of the Data it names, a name that reads
    /// nothing the error. What a signature hashes and holds, as one.</summary>
    public System.Threading.Tasks.ValueTask<@this> Settle(View view) => view.Settle(this);

    /// <summary>The Data this is, as it is here and now, read with this Data's own context where it stands —
    /// carrying this Data's own name and its result flags (Returned, ReturnDepth, Handled), never another's.
    /// <list type="bullet">
    /// <item>A reference (one whole variable) answers the Data it names — a pointer to the same value (a computed,
    /// <c>%Now%</c> or <c>%!goal%</c>, answers what it computes now). Nothing is read through a value door: a
    /// reference to content not yet read stays unread.</item>
    /// <item>A reference that names nothing answers no value (not initialized, as the miss is), failed as reading
    /// it fails anywhere (its own door says the variable is not set) — the one settled answer with no value, so it
    /// is told from a variable that holds a failure.</item>
    /// <item>A value that holds variables (<c>"%name%: %price% kr"</c>, a dict or list holding them) renders here:
    /// the one place a value door is opened, since a template renders by opening the values it names. A name it
    /// can't read fails the render, and that failure is the answer.</item>
    /// <item>A signed Data answers itself: it holds what was signed, as its view took it, and reading it again would make
    /// it something the signature doesn't cover.</item>
    /// <item>A failure, and any other Data, answers itself.</item>
    /// </list></summary>
    public virtual async System.Threading.Tasks.ValueTask<@this> Settle()
    {
        if (!HasVariable || Error != null || Signature != null) return this;
        @this answer;
        if (!IsVariable) answer = await Rendered();
        else
        {
            var named = await Follow(Context);
            answer = named.Copy(Name, named._context);
        }
        answer.Take(this);
        return answer;
    }

    // This value rendered: what its door answers, held under this name. A render that fails answers null, failed with
    // why — nothing of the template is kept, so a name set later doesn't bring it back. Asked of a copy, since this
    // Data may be a program's, shared by every run.
    private async System.Threading.Tasks.ValueTask<@this> Rendered()
    {
        var asked = Copy();
        global::app.error.@this? why;
        try
        {
            var rendered = await asked.Value();
            if (asked.Success) return new @this(Name, rendered, context: _context) { Attachment = Carried?.Copy() };
            why = asked.Error!;
        }
        // a partial template throws the error of a name it can't read; here that is this value's answer, on the Data
        catch (global::app.error.AppException ex) { why = ex.Error; }
        var failed = new @this(Name, Empty, context: _context);
        failed.Fail(why);
        return failed;
    }

    /// <summary>
    /// True when the value holds a variable — the value's own answer (a template's <c>%…%</c>, a
    /// variable itself). <see cref="IsVariable"/> is "%name%" (the whole value IS a reference);
    /// this is "hello %name%" too.
    /// </summary>
    [JsonIgnore]
    public bool HasVariable => _item.HasVariable;

    /// <summary>Is this value (now or in its narrow history) the given type? Asks the value's own
    /// type history.</summary>
    public bool Is(type other) => _item.Is(other);

    /// <summary>Is this value what <paramref name="name"/> names, a type, a kind or a schema's file — the value's own
    /// answer. One that isn't set is no type or kind of plang's; a field that wasn't sent still has its schema's name. One
    /// not yet read (a file) is read when it isn't, as it stands, and the word names a type or a kind: that asks about its
    /// content. One that failed, or whose read does, is nothing, and its failure is there to be answered.</summary>
    public async System.Threading.Tasks.ValueTask<bool> Is(string name, actor.context.@this context)
    {
        if (!Success || !IsInitialized && IsPlangs()) return false;
        if (await _item.Is(name, context)) return true;
        if (_item.IsFinal || !IsPlangs()) return false;
        _ = await Value();
        return Success && await _item.Is(name, context);

        bool IsPlangs() => context.App.type.list.Contains(name) || context.App.type.list.HasKind(name);
    }

    [JsonIgnore]
    public DateTime Created { get; }

    [JsonIgnore]
    public DateTime Updated { get; private set; }

    // Field initializer (not constructor assignment) so identity-preserving wraps (As<T>)
    // can override via `new Data<T>(...) { Properties = source.Properties }` and have the
    // initializer win — assignments in the object initializer fire AFTER field initializers
    // AND after the constructor body.
    //
    // [Out, Store] on a Data's own properties is documentation, not active filtering: a Data
    // writes itself through its view (Output → View.Write), whose record the writer begins and
    // ends (IWriter.BeginRecord/EndRecord), and its own tags are never read for it.
    [JsonIgnore]
    [LlmIgnore]
    [Out, Store]
    public virtual Properties Properties { get => Attachment.Properties; set => Attachment.Properties = value; }

    /// <summary>The properties a program added to this variable's value that the value can't hold itself
    /// (<c>set %name.lang% = "is"</c> on a text) — read with a dot after the value's own members, never with
    /// <c>!</c>, which reads <see cref="Properties"/>. They ride with the value: across the wire and in the store.</summary>
    [JsonIgnore]
    [LlmIgnore]
    [Out, Store]
    internal global::app.type.item.property.list.@this Property
        => Attachment.Property(_context.App.type.list[typeof(global::app.type.item.property.list.@this)]);

    /// <summary>Whether a program added any property to this value — asked without making the list.</summary>
    internal bool HasProperty => Carried?.HasProperty ?? false;

    /// <summary>Whether this value carries any property — asked without making the bag.</summary>
    internal bool HasProperties => Carried?.HasProperties ?? false;

    /// <summary>What this variable's value carries — its properties and its added members, together: a face of this
    /// variable shares it, a copy takes a copy of what it carries (none when it carries none). Made when first asked,
    /// the first made kept.</summary>
    [JsonIgnore]
    [LlmIgnore]
    internal virtual attachment Attachment
    {
        get => System.Threading.LazyInitializer.EnsureInitialized(ref _attachment, static () => new());
        [param: System.Diagnostics.CodeAnalysis.AllowNull] set => _attachment = value;
    }
    private attachment? _attachment;

    // What this value carries as it stands — none until something asks for it.
    internal virtual attachment? Carried => _attachment;


    [JsonConstructor]
    public @this(string name, object? value = null, type? type = null, @this? parent = null,
        actor.context.@this? context = null)
    {
        Name = name;
        // A Data is born with its context — handed, or its parent's; one born without is plang's own bug, at its maker.
        _context = context ?? parent?._context
            ?? throw new System.InvalidOperationException("a Data is born with its context — its maker hands one (or its parent's)");
        // A bare Data may not become a value — it would ride a Clr carrier and reflect
        // recursively on the wire ({name,value,{name,value,…}}). Same rule as SetValueDirect;
        // this catches the Data<object> double-wrap footgun (the implicit operator @this<object>(T)
        // routes here, so a Data assigned where an object is expected lands here). The throw flags
        // the offending caller.
        if (value is @this)
            throw new System.InvalidOperationException(
                "A bare Data may not be stored as a value — it would ride a clr carrier and reflect "
                + "recursively on the wire. Pass the inner value (data.Item / the resolved value), not "
                + "the Data wrapper.\n" + System.Environment.StackTrace);
        // The value is born WITH this Data's context — never context-less then
        // stamped. JSON natives-out here; a plain string stays a string for the
        // type to decide.
        var parsed = _context.Json.Parse(value);
        // A declared, non-polymorphic type owns construction — ONE door. The type
        // forks internally (raw → a lazy source at its format; a built value already
        // of the type → hold; a different built type → re-type via its hook; null →
        // typed absence). A polymorphic stamp / no declared type is the natural lift,
        // the value's own truth stands.
        if (type is { IsNull: false } && !type.Polymorphic)
            // A declared type that doesn't know its class is born through the types with this
            // Data's context, so it does.
            _item = (type.ClrType == null ? _context.App.type.list[type, _context] : type).Make(parsed, _context);
        // Nothing in it (every sentinel: NotFound/Uninitialized/`new Data(name)`) holds the app's null; an
        // already-native item passes through without consulting the registry. Only a raw value to lift reaches
        // the collection.
        else if (parsed is null)
            _item = Empty;
        else if (parsed is global::app.type.item.@this it)
            _item = it;
        else
            _item = global::app.type.item.@this.Create(parsed, _context);
        Parent = parent;
        Path = BuildPath(parent, Name);
        IsInitialized = true;
        Created = System.DateTime.UtcNow;
        Updated = Created;
    }

    /// <summary>
    /// Holds an already-deserialized <paramref name="instance"/> — no type work.
    /// The "decide the type / deserialize" step (the reader) runs at the call site
    /// BEFORE this; Data just carries the result. This is the born-typed shape: a
    /// value arrives as its type, and Data is a dumb holder. (Replaces the
    /// <c>(name, value, type)</c> ctor's Lift+Judge path — see <see cref="type.Deserialize"/>.)
    /// </summary>
    public @this(string name, global::app.type.item.@this instance, @this? parent = null,
        actor.context.@this? context = null)
    {
        Name = name;
        _context = context ?? parent?._context
            ?? throw new System.InvalidOperationException("a Data is born with its context — its maker hands one (or its parent's)");
        _item = instance ?? Empty;
        Parent = parent;
        Path = BuildPath(parent, Name);
        IsInitialized = true;
        Created = System.DateTime.UtcNow;
        Updated = Created;
    }

    /// <summary>A value through the C# implicit conversion, held with no context: the one Data born without one.</summary>
    private protected @this(global::app.type.item.@this instance)
    {
        Name = "";
        _context = null!;
        _item = instance;
        Path = BuildPath(null, Name);
        IsInitialized = true;
        Created = System.DateTime.UtcNow;
        Updated = Created;
    }

    /// <summary>
    /// Applies a declared type judgement to this Data's instance after
    /// construction — the build pipeline's stamping seam (the schema overrides
    /// an LLM-emitted shape; a kind hook refines an authored literal). Same
    /// rules as the entry lift's judgement fold (<see cref="type.Judge"/>).
    /// </summary>
    internal void Declare(type type, global::app.actor.context.@this? ctx = null)
    {
        if (type is not { IsNull: false } || type.Polymorphic) return;
        // The after-the-fact stamp routes through the SAME door as the ctor: the type
        // builds from the current (already-built) value — a value already of the type
        // holds (re-kind if needed), a different built type re-types, a %ref%/variable
        // leaf is left for its own resolution. No Build/Judge context fork.
        // A program-structure Data (an action's param, read context-free) carries no context of
        // its own — the ASK supplies it (the build normalization is the ask). Context travels with
        // the ask: prefer the Data's own, else the caller's.
        _item = type.Make(_item, _context ?? ctx);
    }

    /// <summary>
    /// THE value door — "I am going to use this value, give it to me ready."
    /// The type does everything (loads, parses, renders — it may answer as a
    /// DIFFERENT type: file → dict); Data keeps the answer only when the read
    /// succeeded and the type itself allows (<see cref="global::app.type.item.@this.Cacheable"/> —
    /// parse kept, render never); that one assignment IS the narrow. A failed read
    /// keeps nothing: the value stays what it was, and the failure stays on <see cref="Error"/>.
    /// A Data that has failed gives nothing: its empty value (its app's null), nothing loaded —
    /// what it holds is never used, and is never handed to a caller that does not ask
    /// <see cref="Success"/>.
    /// <para><b>Await once</b> per call site — no store-and-await-twice.</para>
    /// </summary>
    public virtual async ValueTask<global::app.type.item.@this> Value()
    {
        // a read of one that has failed fails as the first did: an option stops again, any other holds the error already
        if (Error is { } error) { Fail(error); return Empty; }
        // No catch here — a load/parse/render failure propagates LOUD (stack
        // intact, exception never lost). The seams that own a consumed error
        // channel catch narrowly: the typed ask (slot error surfaced by the
        // pre-Run guard) and navigation (MaterializeFailed to the developer).
        var answer = await _item.Value(this);
        Keep(answer);
        return answer;
    }

    // What a read answered, kept as this binding's value when the read succeeded and the item allows (a parse kept, a
    // render never) — one rule, whether the read was this binding's own or a use's over it
    private void Keep(global::app.type.item.@this? answer)
    {
        if (Success && answer != null && !ReferenceEquals(answer, _item) && _item.Cacheable) _item = answer;
    }

    /// <summary>
    /// The typed instance — THE value. Internal: for type-internal seams (a
    /// file reading itself through the channel) and the wire writer. Couriers
    /// move the whole Data and never reach here.
    /// </summary>
    internal global::app.type.item.@this? Item => _item;

    /// <summary>
    /// Value door with a fallback for when the resolved value is null — absent slot
    /// or present-null. Lets a handler express a runtime/computed default a static
    /// <c>[Default(...)]</c> can't (<c>await Actor.Value(Context.Actor)</c>). Sync-
    /// completing when the value is already in memory.
    /// </summary>
    public async ValueTask<global::app.type.item.@this?> Value(global::app.type.item.@this? fallback)
        => await Value() ?? fallback;

    /// <summary>
    /// Replaces the value — the write side of the door. The new value lifts to
    /// its typed instance at this seam. A signature it held covers the value it no longer holds, so it goes, and the
    /// Data names no signer for what it never signed.
    /// </summary>
    public virtual void SetValue(object? value)
    {
        Changed();
        _item = global::app.type.item.@this.Create(_context.Json.Parse(value), _context);
        Updated = System.DateTime.UtcNow;
        IsInitialized = true;
    }

    /// <summary>
    /// What is in memory NOW — sync, no I/O, no parse, no resolve: THE
    /// INSTANCE, whatever it currently is (an unparsed source, a carrier, a
    /// final-form value). ToString, Equals and debug views read here; they
    /// never load. A consumer that needs raw CLR is a .NET edge → Clr.
    /// </summary>
    public virtual global::app.type.item.@this Peek() => _item;

    /// <summary>This optional carrier as the step gave it: null when it wasn't given (absent), else what it
    /// is — a reference (<c>%file%</c>) the Data it names, unread (<see cref="Follow"/>); any other value
    /// itself, resolved. Its <c>Success</c> says whether it resolved: a given carrier that didn't (an unset
    /// <c>%size%</c>) is its own answer, never "not given" (which would quietly take a default).</summary>
    public virtual async System.Threading.Tasks.ValueTask<@this?> Given()
    {
        if (!IsInitialized) return null;
        var named = await Follow(Context);
        if (ReferenceEquals(named, this) && Success) await Value();
        return named;
    }

    /// <summary>This carrier as the step gave it, read where it is written (<see cref="Settle"/>: a reference the Data
    /// it names, a template rendered with the step's variables; itself when absent), handed to <paramref name="then"/>
    /// — what a list action adds, sets or compares is what was written, as it reads now, never a template read again
    /// later. When it didn't resolve (a %variable% that holds nothing, a template naming one), its failure is the
    /// answer, never compared or stored as its own text.</summary>
    public async System.Threading.Tasks.Task<@this> Given(System.Func<@this, System.Threading.Tasks.Task<@this>> then)
    {
        var given = await Settle();
        return given.Success ? await then(given) : given;
    }

    /// <summary>This Data as written to a variable where <paramref name="previous"/> was: itself — unless its value
    /// keeps what it replaces (<see cref="global::app.type.item.@this.Replace"/>, a task keeping the tasks written
    /// before it), then a Data of what the value became. Asked once, by the write, after the value settled.</summary>
    public virtual async System.Threading.Tasks.ValueTask<@this> Replace(
        System.Func<System.Threading.Tasks.ValueTask<global::app.type.item.@this?>> previous)
    {
        if (Peek() is not { } item) return this;
        var became = await item.Replace(previous);
        return ReferenceEquals(became, item) ? this : new @this(Name, became, context: Context);
    }

    /// <summary>What this carrier holds, handed to <paramref name="then"/> as a <typeparamref name="TAs"/> —
    /// or, when it failed or exits the goal (an ask the gate suspends on), this carrier itself; when what it
    /// holds isn't one, a NotA error. A reference (<c>%x%</c>) is followed to what it names first (as the typed
    /// Use resolves it); the value is taken as held, never materialized.</summary>
    public async System.Threading.Tasks.Task<@this> Use<TAs>(System.Func<TAs, System.Threading.Tasks.Task<@this>> then)
    {
        if (!Success || Exits) return this;
        var carrier = await Follow(Context);
        if (!carrier.Success || carrier.Exits) return carrier;
        if (carrier.Peek() is not TAs value)
            return Context.Error(new global::app.error.@this(
                $"'{Name}' is {(carrier.Peek().IsNull ? "empty" : $"a {carrier.Type.Name}")}, not a {(global::app.type.item.@this.NameOf(typeof(TAs)))}", "NotA", 400));
        return await then(value);
    }

    /// <summary>The undecoded source form, or null for an authored/parsed value. Internal — never on the wire.</summary>
    internal object? Raw => (_item as global::app.type.item.source)?.Raw;

    /// <summary>
    /// Updates the instance without triggering Value setter side effects (no unwrap,
    /// no rebinding). A retype holds its source's value whole through it (<c>data&lt;T&gt;.From</c>); do not
    /// add callers. A value that is no item is carried by a <c>clr</c>, so the slot stays item-typed.
    /// </summary>
    internal void SetValueDirect(object? value)
    {
        // A bare Data may not become a value — wrapping one in a Clr makes the
        // carrier reflect the Data on the wire, recursively ({name,value,{name,value,…}}).
        // Same rule as type.Create: nested Data rides inside an owning wrapper type,
        // never as the value itself. The throw flags the offending caller.
        if (value is @this)
            throw new System.InvalidOperationException(
                "A bare Data may not be stored as a value (SetValueDirect) — it would ride a clr carrier "
                + "and reflect recursively on the wire. Pass the inner value, not the Data wrapper.\n"
                + System.Environment.StackTrace);
        _item = value is null ? Empty
            : value as global::app.type.item.@this
            ?? new Clr(value, _context);
        Updated = System.DateTime.UtcNow;
        IsInitialized = true;
    }

    [JsonPropertyName("type")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [Out, Store]
    public type Type
    {
        get
        {
            // Pure forward — the instance owns its identity and mints the entity itself. The
            // facts come from its full type when someone navigates in with a context.
            return _item.Type;
        }
    }

    /// <summary>
    /// The value's kind — read from the instance's own entity (the single
    /// owner). Stays null for types without a kind.
    /// </summary>
    [JsonIgnore]
    public string? Kind => _item.Type.kind is { IsEmpty: false } kind ? kind.Name : null;

    /// <summary>
    /// Enumerates as (key, value) Data pairs. Data owns the knowledge of how to iterate:
    /// dictionaries yield (dictKey, dictValue), lists yield (index, element),
    /// single values yield (0, value). All results are Data — callers never see raw objects.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<IEnumerable<(@this key, @this value)>> EnumerateItems()
    {
        // A value-slot %var% names a binding, not content: what it names is enumerated (Follow — the value
        // door stays shut, so a real list/dict is walked in place), and this carrier stays as it is. A name
        // that holds nothing enumerates the carrier itself.
        var value = await Follow(_context);
        var walked = value.IsInitialized ? value : this;
        // Content not yet read (a {item, kind: json} holding its raw, a template container still a wire slice) is read
        // first: its value is the real list/dict, so foreach walks its elements — not the one unread source. A list or
        // dict already read is walked as it is, each element read when the loop reaches it.
        if (walked._item is global::app.type.item.source)
            return (await walked.Value()).EnumerateItems(_context);
        return walked._item.EnumerateItems(_context);
    }

    /// <summary>Presence — "was it given": this Data holds a value, not the null item (an absent Data,
    /// <c>IsInitialized == false</c>, holds the null item too). A different question from truthiness:
    /// <c>""</c>, <c>0</c> and <c>false</c> are present, and not truthy (<see cref="ToBooleanAsync"/>). Whether there is
    /// anything in it is a third (<see cref="IsEmpty"/>): <c>""</c> is empty, <c>0</c> and <c>false</c> aren't.</summary>
    public bool HasValue => Peek() is not global::app.type.item.@null.@this;

    // The null *value* — a present null holding its app's null, so IsInitialized is true (distinct from
    // NotFound/Uninitialized, which hold it with IsInitialized false). The null hosts null's behavior (always
    // falsy, null==null) so `is null` value-switches dissolve.
    public static @this Null(string name, actor.context.@this context) => new(name, context: context);
    public static @this NotFound(string name, actor.context.@this context)
        => new(name, context: context) { IsInitialized = false };
    /// <summary>A field a schema has that wasn't sent: nobody gave it (<see cref="IsInitialized"/> is false), and it holds
    /// a null of <paramref name="type"/>, the field's.</summary>
    internal static @this NotFound(string name, global::app.type.@this type, actor.context.@this context)
        => new(name, new global::app.type.item.@null.@this(type), context: context) { IsInitialized = false };
    public static @this Uninitialized(string name, actor.context.@this context) => NotFound(name, context);

    /// <summary>Whether this is a field a schema has that wasn't sent: it reads as empty, where any other name that isn't
    /// there is the error.</summary>
    [JsonIgnore]
    internal bool IsUnsent => !IsInitialized && !Type.IsNull;

    /// <summary>
    /// THE typed ask — "I need a T." One branchless line: the door makes the
    /// value ready (load/parse/render — the TYPE does everything), then the
    /// TARGET constructs itself from the answer
    /// (<see cref="global::app.type.item.ICreate{TSelf}"/> — pass-through and
    /// chain facet by default, real conversions per type, decline with the
    /// type's own reason on the returned envelope). <b>Conversion never
    /// rebinds</b> — the answer is a view for this caller; only
    /// <see cref="Value()"/>'s own answer rebinds. Context rides this Data —
    /// never a parameter.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<T?> Value<T>()
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        // A name slot wants the reference itself (its name), not its value — so it must
        // NOT open the door (the door resolves a reference to what it points at). Every
        // other slot opens the door: a reference resolves through it, a container
        // deep-renders, and the resolved value's own type then converts to T.
        if (T.IsName && Peek() is T name)
            return T.Create(name, null, this);
        // One nobody gave (an option its step left out) makes nothing, and leaves no error: it is never why an action
        // failed. A variable that isn't set is no null here, and is asked
        if (Success && !IsInitialized && Peek().IsNull) return null;
        return await Made<T>(await Value());
    }

    // The T that value, what this Data was read as, is made into.
    private protected async System.Threading.Tasks.ValueTask<T?> Made<T>(global::app.type.item.@this value)
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        // a read that failed has said why — nothing is made from it
        if (!Success) return null;
        // plang's null, held or read through a variable, is no T: nothing is made from it, nothing declined — whoever
        // needs a value says so (Use: ValueRequired)
        if (value.IsNull && value is not T) return null;
        // a type selected by key answers the one the value names (a goal by its name), as this Data's asker sees it;
        // one it names but can't hand (a goal not built) says why; a key naming none goes on to the type's birth
        if (T.IsSelected && value is not T && Context != null && await T.Select(value, Context) is { IsInitialized: true } chosen)
        {
            if (chosen.Success) return chosen.Peek() as T;
            Fail(chosen.Error!);
            return null;
        }
        // T is made by the app's type for it: this Data's asker names the app (a Data the C# operator made has no
        // asker, so its refusal check holds a type built from T)
        var type = Context?.App.type.list[typeof(T)];
        return value.Refuses(type ?? new global::app.type.@this(typeof(T)), this) ? null : T.Create(value, type, this);
    }

    /// <summary>
    /// Forms the typed slot binding from this resolved Data and an already-built
    /// answer instance — a <c>Data&lt;T&gt;</c> view under THIS binding's identity
    /// (Name, Context; Properties aliased by reference). The
    /// answer is the instance the typed ask produced; a null answer carries this
    /// binding's failure across (the typed ask's decline landed it here via
    /// <c>Fail</c>), so the formed slot's <c>Success</c> mirrors the source.
    /// </summary>
    internal @this<T> As<T>(T? answer) where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        // the same binding: what it carries is shared, and its result (the signature it arrived in too: verify
        // re-hashes what it holds) is the typed view's
        var clone = new @this<T>(Name, default, null, Parent, _context) { Attachment = Attachment };
        clone.Take(this);
        clone._item = answer ?? Empty;
        // A declined ask lands its reason on this binding (asking.Fail) and answers null: the typed view holds no value
        if (answer == null && Error != null) clone.IsInitialized = false;
        return clone;
    }

    /// <summary>
    /// The typed FACE of this binding — a <see cref="@this{T}"/> over the SAME value, with
    /// NO resolution and NO clone of the value. Shares <c>_item</c>, Context and Properties by
    /// reference: this binding and the view are two handles on one variable.
    /// It is <see cref="Value{T}"/> MINUS the resolve — the dispatch hands a typed view onto
    /// the action's property; the handler's own <c>.Value()</c> opens the door later. An
    /// already-<c>Data&lt;T&gt;</c> binding is returned as itself.
    /// </summary>
    internal @this<T> As<T>() where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
        => this is @this<T> already ? already : Face<T>(_context);

    /// <summary>This binding as an action's option <paramref name="name"/>, typed as the action takes it and unread
    /// (<see cref="option{T}"/>): a read that fails stops the step.</summary>
    internal option<T> Option<T>(string name)
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T> => new(this, name);

    // The typed face over this binding's value, born under the given context.
    internal @this<T> Face<T>(actor.context.@this? context) where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        // the same binding: what it carries is shared, and its result (the signature it arrived in too) is the face's
        var view = new @this<T>(Name, default, null, Parent, context) { Attachment = Attachment, IsInitialized = IsInitialized };
        view.Take(this);
        view._item = _item;
        return view;
    }

    /// <summary>
    /// THE comparison entry — the thin async door. Both operands are awaited through
    /// their door (a source parses to its real shape, a scalar/template renders, a
    /// container returns itself with elements still lazy), then the VALUE reconciles
    /// itself: <see cref="global::app.type.item.@this.Compare"/> picks the driver by
    /// <see cref="global::app.type.item.@this.Rank"/> and orders in caller order —
    /// <c>Less</c> means <c>this &lt; other</c>. Null policy is <c>@null</c>'s own
    /// behavior (it outranks every value, so its <c>Order</c> answers <c>%x% == null</c>).
    /// </summary>
    // Comparing needs the content: both operands are read (a json source parses once and the Data keeps it), so the
    // compare ranks the real values, not an unread source.
    public async ValueTask<Comparison> Compare(@this other)
        => await (await Value()).Compare(await other.Value(), _context);

    /// <summary>
    /// What is in memory now, asked its truthiness — sync, no read. The value answers (empty text, zero,
    /// false, an empty list or dict and null are not truthy); an absent Data holds the null item, which
    /// answers for it. For a value that may still need reading (a reference, a literal, a file's content)
    /// ask <see cref="ToBooleanAsync"/>.
    /// </summary>
    public bool ToBoolean() => Peek().IsTruthy();

    /// <summary>
    /// THE truthiness door. What this holds (<see cref="Held"/>: a reference followed, the value opened) answers for itself: null, "",
    /// 0, false, [] and {} are not truthy, and a value that doesn't exist is the null item, which is not
    /// either; a path answers "does it exist" (I/O, hence async). A failure on the way is this Data's
    /// (its <c>Success</c> says so), answering false.
    /// </summary>
    public async System.Threading.Tasks.Task<bool> ToBooleanAsync()
        => await (await Held()).AsBooleanAsync(_context);

    /// <summary>
    /// Whether there is nothing in what this holds (<see cref="Held"/>), the value's own answer: no characters, no rows,
    /// no bytes. A value that doesn't exist is the null item, which is empty; <c>0</c> and <c>false</c> are something. A
    /// failure on the way is this Data's (its <c>Success</c> says so), answering false.
    /// </summary>
    public async ValueTask<bool> IsEmpty()
    {
        var value = await Held();
        if (!Success) return false;
        // a value that has to look (a folder) says why it couldn't as a thrown program error
        try { return await value.IsEmpty(_context); }
        catch (global::app.error.AppException ex)
        {
            Fail(ex.Error);
            return false;
        }
    }

    /// <summary>
    /// What this holds, read, as a question asks it (truthiness, equality): a reference (<see cref="IsVariable"/>)
    /// answers what it names, and a reference to nothing — an unset variable, a property its value hasn't —
    /// is a failed read (a field a schema has that wasn't sent answers the null item); any other value is opened
    /// through its door (a literal parses, a template renders, a file's content is read). A failure on the
    /// way is this Data's, as a read's is, and the answer is the absent item; a Data that already failed is
    /// not read again (a second read would replace its first error).
    /// </summary>
    public async ValueTask<global::app.type.item.@this> Held()
    {
        if (Error is { } error) { Fail(error); return Peek(); }
        var named = await Follow(_context);
        var value = await named.Value();
        if (ReferenceEquals(named, this) || named.Success) return value;
        Fail(named.Error!);
        return Empty;
    }

    /// <summary>
    /// A new Data over the same value (no deep copy — see <see cref="Clone"/>): the value is shared by
    /// reference (values are immutable, so sharing is safe; signed/typed values survive), the property
    /// BAG is copied while the values inside it stay shared, so `set %y!NewProp% = 1` lands on %y%
    /// only. Events are not copied — a copy that goes through Variables.Set() gets its events there.
    /// </summary>
    public @this Copy() => Copy(Name, _context);

    /// <summary>The copy under a new name — renaming a value into a new slot (a goal-call argument,
    /// `set %y% = %x%`).</summary>
    public @this Copy(string name) => Copy(name, _context);

    /// <summary>The copy born under <paramref name="context"/> — a goal call hands the callee its own
    /// Data over the caller's argument, so the callee binds it in its own scope and never writes the original.</summary>
    public @this Copy(actor.context.@this context) => Copy(Name, context);

    private protected virtual @this Copy(string name, actor.context.@this? context)
    {
        // the copy holds the same value: a value never changes, so a change through one holder makes a new value there and
        // never reaches the value another holder's signature covers
        var copy = new @this(name, _item, Parent, context) { Attachment = Carried?.Copy() };
        copy.Take(this);
        // a miss copied is still a miss, never a present null
        copy.IsInitialized = IsInitialized;
        return copy;
    }

    /// <summary>
    /// Deep-clones this Data including its value. Events are intentionally not copied —
    /// clones that go through Variables.Set() get events wired at storage time.
    /// </summary>
    public virtual @this Clone()
    {
        var clone = new @this(Name, _item.Clone(), context: _context) { Attachment = Carried?.Copy() };
        clone.Take(this);
        return clone;
    }

    public override string ToString() =>
        Success ? Peek()?.ToString() ?? "(null)" : $"Error: {Error?.Message}";


    private static string BuildPath(@this? parent, string name)
    {
        if (parent == null)
            return name;

        if (int.TryParse(name, out _))
            return $"{parent.Path}[{name}]";

        return $"{parent.Path}.{name}";
    }

    /// <summary>The .NET-edge read with a fallback: resolves the value and lowers
    /// it to the CLR <typeparamref name="TClr"/> (the type's own
    /// <see cref="@this.Clr{T}"/>), answering <paramref name="fallback"/> when the
    /// value is absent. One honest expression for "give me the primitive here,
    /// this default if there's nothing" at a real .NET boundary (a string dict
    /// key, a .NET API arg).</summary>
    public async ValueTask<TClr> Clr<TClr>(TClr fallback)
    {
        var v = await Value();
        return v is null ? fallback : v.Clr<TClr>() ?? fallback;
    }

    /// <summary>Structural conversion of THIS row to <typeparamref name="T"/> — the
    /// value converts itself (<see cref="@this.Clr{T}"/>) from its in-memory form
    /// (<see cref="Peek"/>), not its resolved one. A plang-typed target keeps its
    /// door (a <c>text</c> asked for as <c>text</c> is identity), so resolution stays
    /// deferred to the perimeter. The sync, structural sibling of
    /// <see cref="Clr{TClr}(TClr)"/> — used by a consumer enumerating a list:
    /// <c>row.Clr&lt;LlmMessage&gt;()</c>.</summary>
    internal T? Clr<T>() => (T?)Clr(typeof(T));

    /// <summary>This row's value lowered to <paramref name="target"/>, asked with this Data's
    /// context — an undecoded wire decodes with it.</summary>
    internal object? Clr(System.Type target) => Peek().Clr(target, _context);
}

/// <summary>
/// Generic Data that carries a strongly-typed value.
/// Inherits from Data, so it satisfies Task&lt;Data&gt; in the interface chain.
/// </summary>
// Data<T> reads/writes through the same context-ful Wire (reads) and Output (writes) as Data —
// CanConvert covers the generic; there is no type-attribute converter.
public class @this<T> : @this
    where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
{
    /// <summary>
    /// Typed value door — the <see cref="@this.Value"/> door, narrowed to
    /// <typeparamref name="T"/>: the same one-line typed ask (the TARGET
    /// constructs itself via its Create), answering the instance directly.
    /// A decline lands its typed error on THIS binding (the slot the handler
    /// observes), answer null. An option of the action running that holds nothing answers its setting; with no
    /// setting, its default; one that is required and has neither stops the step.
    /// </summary>
    public new async ValueTask<T?> Value()
    {
        // a name slot takes the name, never what it names; one nobody gave answers nothing at once
        if (T.IsName || !IsInitialized) return await Value<T>();
        var item = await base.Value();
        var value = await Made<T>(item);
        if (!Success || !item.IsNull) return value;

        // the action running, whose option this is when it has one of this name
        if (Context?.call.Current?.Action is not { } action
            || action.Module[action.Name]?.Property[Name] is not { } property) return value;

        if (await Read(await Context.Setting.Get(action, Name)) is { IsNull: false } setting) return setting;
        if (!Success) return null;

        // the default the build froze, else the class's
        var @default = action.Default[Name] ?? property;
        if (await Read(new global::app.data.@this(Name,
                @default.Value ?? @default.Type.Make(@default.Default, Context), context: Context)) is { IsNull: false } answer)
            return answer;
        if (!Success) return null;

        // an open slot takes the null itself
        if (value == null && action.Refusal(Name) is { } refusal) Fail(refusal);
        return value;
    }

    // A setting or a default, read as this slot's type; why it can't be is this option's failure, which stops it.
    private async ValueTask<T?> Read(@this given)
    {
        if (!given.IsInitialized) return null;
        var typed = given.Face<T>(Context);
        var value = await typed.Value<T>();
        if (typed.Error is { } error) Fail(error);
        return value;
    }

    /// <summary>This slot holds a type selected by key (a goal by its name) — one that exists, known only at run.</summary>
    public bool IsSelected => T.IsSelected;

    public @this(string name = "", T? value = default, type? type = null, @this? parent = null,
        actor.context.@this? context = null)
        : base(name, value, type, parent, context) { }

    // A value through the C# implicit conversion, held with no context.
    private @this(T value) : base(value) { }

    /// <summary>Settles as a <typeparamref name="T"/> slot: what the reference names, made into a
    /// <typeparamref name="T"/> — a typed slot is the action's promise, and an action answering its slot answers
    /// one. A value already a <typeparamref name="T"/> is handed over as it is; one that isn't is made by
    /// <typeparamref name="T"/>'s own build, content not yet read still unread (it reads at its first use); one
    /// <typeparamref name="T"/> declines answers why. A miss stays the miss (no value): a typed hold would make it a
    /// present null.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Settle()
    {
        var settled = await base.Settle();
        if (ReferenceEquals(settled, this) || !settled.IsInitialized) return settled;
        if (settled.Success && settled.Peek() is not (T or global::app.type.item.@null.@this))
        {
            // the settle's own copy, made into the slot's type
            try { settled.Declare(settled.Context.App.type.list[typeof(T)], settled.Context); }
            catch (global::app.error.DeclinedException declined) { return settled.Context.Error(declined.Error); }
        }
        return From(settled);
    }
    public new static @this<T> FromError(global::app.error.@this error, actor.context.@this context)
        => new("", context: context) { Error = error };

    /// <summary>Typed absent slot — non-null Data, <c>IsInitialized == false</c>. The
    /// optional-param null model: the reference is never null, only the value is.</summary>
    public new static @this<T> Uninitialized(string name, actor.context.@this context)
        => new(name, context: context) { IsInitialized = false };

    /// <summary>Typed <see cref="@this.Value(object?)"/> — resolved value, or
    /// <paramref name="fallback"/> when null (absent or present-null).</summary>
    public async ValueTask<T?> Value(T fallback)
    {
        var v = await Value();
        return v ?? fallback;
    }

    /// <summary>A typed carrier as the step gave it: null when absent, else itself, resolved through its typed
    /// door — the slot's type asks for the conversion (a number from text); its <c>Success</c> says whether it
    /// resolved.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Given()
    {
        if (!IsInitialized) return null;
        if (Success) await Value();
        return this;
    }

    /// <summary>This carrier's value, handed whole to <paramref name="then"/> — or, when it didn't resolve
    /// (an unset %var%, a bad scheme) or exits the goal (an ask), this carrier itself, its error the answer;
    /// when it resolved to nothing, a ValueRequired error. Only this carrier is resolved, and one that
    /// already failed answers the error it holds: an option stops the step with it, any other is the answer.</summary>
    public async System.Threading.Tasks.Task<@this> Use(System.Func<T, System.Threading.Tasks.Task<@this>> then)
    {
        var value = await Value();
        if (!Success || Exits) return this;
        if (value is null)
            return Context.Error(new global::app.error.@this($"'{Name}' has no value", "ValueRequired", 400));
        return await then(value);
    }


    /// <summary>
    /// Explicit pass-through: retype a base <see cref="@this"/> as
    /// <see cref="@this{T}"/> without re-wrapping. Use this when a method
    /// declared <c>Task&lt;Data&lt;T&gt;&gt;</c> needs to forward a base
    /// <see cref="@this"/> coming back from a provider/dispatch — bypasses the
    /// implicit-operator double-wrap (`Data&lt;T&gt;{ Value = innerData }`)
    /// because the compiler prefers this explicit factory.
    ///
    /// Intended for error/sentinel propagation across typed boundaries — the
    /// idiomatic call site is <c>if (!source.Success) return Data&lt;T&gt;.From(source);</c>.
    ///
    /// What is forwarded: Type, Error, Handled, Returned, ReturnDepth,
    /// Signature, Snapshot, and Properties (shared reference — forwarded
    /// metadata, not deep-cloned; mutating the new Data's Properties mutates
    /// the source's).
    ///
    /// Value handling is lossy by design: <c>source.Value is T t ? t : default</c>.
    /// When the source carries a successful value not assignable to T, Value
    /// silently coerces to <c>default(T?)</c>. Safe at the idiomatic call site
    /// because that branch only fires on an errored source (Value typically
    /// null already). For the round-trip case where T = object, every value is
    /// an object and Value is always preserved. If the source is already
    /// <see cref="@this{T}"/>, it is returned unchanged.
    /// </summary>
    public static @this<T> From(@this source)
    {
        if (source is @this<T> already) return already;
        // Born WITH the source's context — a retype/copy inherits the context the
        // source was born with, never null (a null here would make the held value
        // context-less). Constructed value-less so the ctor runs no Build/Create;
        // the instance is then held AS-IS below.
        var copy = new @this<T>(source.Name, context: source.Context) { Attachment = source.Attachment };
        copy.Take(source);
        // Hold the source's instance whole — no re-Build. A re-Build would re-resolve
        // a %ref%/variable value (breaking variable.set's store-as-is) and would
        // re-run type work on an already-built value. This also carries the
        // sentinel/courier passthrough: an errored or suspended source whose value
        // isn't T rides whole so its own type and exit semantics survive the boundary.
        if (source.Item != null)
            copy.SetValueDirect(source.Item);
        // a miss retyped is still a miss, never a present null
        copy.IsInitialized = source.IsInitialized;
        return copy;
    }

    /// <summary>
    /// Allows direct assignment of T values to data.@this&lt;T&gt; properties.
    /// FOOTGUN: when T = object and the source is itself a Data subtype, this
    /// silently wraps (Data&lt;object&gt;{ Value = Data&lt;bool&gt;{...} }) instead of
    /// passing through. Code that intentionally returns a Data&lt;T&gt; from a
    /// method declared Task&lt;Data&lt;object&gt;&gt; must use the explicit factory
    /// (`data.@this&lt;object&gt;.Ok(...)`) — never `return innerData;`.
    /// </summary>
    public static implicit operator @this<T>(T value) => value is null
        ? throw new System.InvalidOperationException(
            $"a null {typeof(T).Name} through the implicit conversion has no app to be the null of — make it through a context")
        : new(value);
}

/// <summary>
/// Dynamic Data — a Data found at every read (<c>%Now%</c>, <c>%!app%</c>, <c>%!event%</c>: the call stack's
/// running event), built with the asker's context. It answers the whole Data it stands for: its value and its
/// properties are the found Data's; none found, the null value and an empty bag. The lazy mechanism is the
/// TYPE's, not Data's: the cell holds a <see cref="global::app.type.item.computed"/> whose own door answers
/// fresh and is never kept.
/// </summary>
public class DynamicData : @this
{
    // The cell this Data holds — the computed stores no context; this Data passes its own each
    // time it asks.
    private readonly global::app.type.item.computed _cell;

    // Finds the Data this stands for, per read, with the asker's context.
    private readonly Func<actor.context.@this, @this?> _find;

    /// <summary>A Data <paramref name="found"/> at each read. <paramref name="declared"/> labels what it is
    /// before it is read (<c>%Now%</c> is a datetime).</summary>
    public DynamicData(string name, Func<actor.context.@this, @this?> found, actor.context.@this context, type? declared = null)
        : this(name, new global::app.type.item.computed(asker => found(asker)?.Peek(),
            declared?.IsNull == false ? context.App.type.list[declared, context] : context.App.type.list["item"]),
            found, context)
    {
    }

    private DynamicData(string name, global::app.type.item.computed cell, Func<actor.context.@this, @this?> find,
        actor.context.@this context)
        : base(name, cell, context: context)
    {
        _cell = cell;
        _find = find;
    }

    internal override attachment Attachment
    {
        get => _find(Context)?.Attachment ?? base.Attachment;
        [param: System.Diagnostics.CodeAnalysis.AllowNull] set => base.Attachment = value;
    }

    internal override attachment? Carried => _find(Context)?.Carried ?? base.Carried;

    /// <summary>In memory now = the current computation, lifted with this Data's context.</summary>
    public override global::app.type.item.@this Peek() => _cell.Compute(Context);

    /// <summary>A computed value is computed at each read — written to a variable it is itself, never computed then
    /// (its answer may not exist yet, as an actor's identity while the actor is born).</summary>
    public override System.Threading.Tasks.ValueTask<@this> Replace(
        System.Func<System.Threading.Tasks.ValueTask<global::app.type.item.@this?>> previous) => new(this);

    /// <summary>A copy captures the current answer — `set %start% = %Now%` holds the moment of the
    /// set, not a live cell. Computed once, with the copy's context (the asker's), its value and what it carries as one.</summary>
    private protected override @this Copy(string name, actor.context.@this? context)
    {
        var ctx = context ?? Context;
        var found = _find(ctx);
        return new @this(name, found?.Peek(), context: ctx) { Attachment = (found?.Carried ?? base.Carried)?.Copy() };
    }
}

