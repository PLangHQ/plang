using app.Attributes;

namespace app.module.variable;

/// <summary>
/// Sets a variable in the current context's variable store.
/// When Default is true, only sets if the variable doesn't already exist.
///
/// variable.set is the binding site. With no `as` clause it shallow-clones the source
/// Data under the target name — value (lazy raw included), type, signature and
/// properties shared by reference, no materialize, no deep clone. A `Type` clause
/// converts/mints the declared Data&lt;T&gt;. Variables.Set then replaces the binding
/// (Data values are never mutated in place), carrying event subscribers across the name.
/// </summary>
[Action("set", Cacheable = false)]
public partial class Set : IContext, IScope, IKeep
{
    /// <summary>At the build's walk: the name takes what the build knows the value is: the type the step declares, its
    /// file read, with a literal made as it; or, when it declares none, one literal, or one whole variable the store knows. A
    /// template or a variable the store doesn't know, set as no type, a type held in a variable, or nothing leaves the name
    /// unknown, whatever it held. A setting (<c>%!x%</c>), a property
    /// (<c>%x!p%</c>) and a write deeper in are no change to what is known; nor is a default, since the name may hold
    /// something already. Answers why it can't be: a type that doesn't read, or a write to what isn't there.</summary>
    public async Task<global::app.error.@this?> Scope()
    {
        // the type and the default asked without stopping: what a %variable% holds is known only at run
        var name = await Name.Value();
        if (!Type.HasVariable && await Type.Given() is { Success: false }) return Type.Error;
        if (name == null || name.Code.Root.Name.StartsWith('!')) return null;
        if (name.Code.Count != 1) return name.Known(Context, isWrite: true).Error;
        if (await Default.Given() is { Success: true } && (await Default.Value())?.IsTruthy() == true) return null;

        var known = Type?.Peek() is { IsNull: false } ? await Declared(name) : await Given(name);
        if (known == null) await Context.Variable.Remove(name.Code.Root.Name);
        else if (!known.Success) return known.Error;
        else await name.Set(known, Context);
        return null;
    }

    // What the build knows of a value the step declares a type of; null when a variable says which type.
    private async Task<data.@this?> Declared(global::app.type.item.variable.@this name)
    {
        if (Type!.HasVariable || await Type.Value() is not { } type) return null;
        if (!type.IsShaped && !Value.HasVariable && await Value.Value() is { IsNull: false } literal)
            return Made(name.Code.Root.Name, literal, type);
        // its type is known and what it holds isn't, so no option judges it: a text may be any
        return new data.@this(name.Code.Root.Name, new global::app.type.item.@null.@this(type), type, context: Context);
    }

    // What the build knows of a value the step declares no type of: a literal is the value it is, a whole variable what
    // the store holds for it, else the type it leads to. Null for anything else, one with a key that isn't known yet among
    // them.
    private async Task<data.@this?> Given(global::app.type.item.variable.@this name)
    {
        if (!Value.IsVariable) return !Value.HasVariable && await Value.Value() is { IsNull: false } ? Binding(name, Value) : null;
        if (await Value.Follow(Context) is { IsInitialized: true, Success: true } held) return held;
        return Value.Peek().Variable[0].Known(Context) is { IsInitialized: true, Success: true } known ? known : null;
    }

    // The literal the step holds, made as the type it declares; one that doesn't make it is the type's own reason.
    private data.@this Made(string name, global::app.type.item.@this literal, global::app.type.@this type)
    {
        try { return new data.@this(name, Context.App.type.list[type, Context].Make(literal, Context), context: Context); }
        catch (global::app.error.AppException refused) { return Context.Error(refused.Error); }
    }

    // What the variable binds: a Data of its own over the value, carrying what the given Data carries — a root's under
    // the root's name, a write deeper in under the value's own (the container holds it under its key). Never the given
    // Data itself, which may be another variable's binding (%x%, %x.a%); the value is shared, since a value never
    // changes: a write through either makes a new value there and never reaches the other.
    private data.@this Binding(global::app.type.item.variable.@this name, data.@this value)
        => value.Copy(name.Code.Count == 1 ? name.Code.Root.Name : value.Name);

    /// <summary>Build-time judgement of my own properties, read as authored — Peek, never the
    /// value door: a %var% is unknown at build and defers to Run.</summary>
    public async System.Threading.Tasks.Task<global::app.error.@this?> Validate()
    {
        // The strict probe reasons over the value's raw face at this proven leaf (ValidateKind is
        // CLR-facing machinery).
        // Strict kind enforcement at build for literals: the user-named type entity (a type, not a
        // string) against the literal's content. %var% values defer to Run. The raw face is read only
        // here, where a strict type asks for it — through the value's Data, which decodes the line's own
        // slice with its context.
        if (Type?.Peek() is global::app.type.@this t && t.Strict && !t.kind.IsEmpty && !Value.HasVariable
            && await Value.Value() is { } item
            && (item is global::app.type.item.@this value ? value.Backing : item) is { } valueBacking)
        {
            var clr = t.ClrType;
            if (clr != null && typeof(global::app.data.IKindValidatable).IsAssignableFrom(clr))
            {
                var probe = TryInstantiateValidator(clr, valueBacking);
                if (probe is global::app.data.IKindValidatable v)
                {
                    var (ok, actual) = v.ValidateKind(valueBacking, t.kind.Name);
                    if (!ok)
                        return new global::app.error.ProgramError(
                            $"Strict kind mismatch: declared {t.Name}/{t.kind}"
                            + (actual != null ? $" but content is {actual}." : "."),
                            key: "StrictKindMismatch");
                }
            }
        }

        // A literal is made as the type the step declares, here at build: one that doesn't make it (`"30s" as iso
        // duration`) is the step's error, with the type's own reason, so the LLM fixes the step. A %var% defers to Run.
        if (Type?.Peek() is global::app.type.@this type && !Value.HasVariable && await Value.Value() is { } literal)
            return Made(Value.Name, literal, type).Error;
        return null;
    }

    public partial data.@this<app.type.item.variable.@this> Name { get; init; }
    public partial data.@this Value { get; init; }
    /// <summary>
    /// Optional <c>as</c> clause. Carries the whole <c>type</c> entity (Name,
    /// Kind, Strict) the LLM constructed — replaces the historical bare string.
    /// <c>Start</c> reads <c>Type.Value.Name</c> to resolve the CLR type via the
    /// registry and stamps the entire entity (kind included) onto the minted
    /// variable.
    /// </summary>
    public partial data.@this<global::app.type.@this>? Type { get; init; }
    /// <summary>Whether the value is a default — `set default %x% = …` writes only where nothing is.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Default { get; init; }

    // Build-time: with no `as` clause, adopt the type of what I capture. The
    // preceding action published its return as %!buildData%; I take its type onto
    // my own Type parameter. An explicit user hint (Type present) wins — I only
    // stamp when absent. The build pass stays generic; the decision lives here.
    // (Build-scoped handle, distinct from runtime's %!data%, which the System
    // actor is actively using while the builder runs.)
    public async Task<data.@this> Build()
    {
        // The type of what I capture (%!buildData%, published by the build pass from the preceding action) becomes my
        // Type property on the program action. An authored Type property already present is left alone.
        if (__action["Type"] != null) return Context.Ok();

        var source = (await Context.Variable.Get("!buildData")).Peek();
        var inferred = source as global::app.type.@this;
        if (inferred == null && source is global::app.type.item.text.@this t && t.ToString() is { Length: > 0 } n
            && await Context.App.type.Get(n, Context) is { Success: true } named)
            inferred = await named.Value();
        if (inferred is { IsNull: false })
            __action.Property.Add(new global::app.type.property.@this
                { Name = "Type", Type = Context.App.type.list["type"], Value = inferred });
        return Context.Ok();
    }

    public async Task<data.@this> Start()
    {
        // Resolve the name door up front; the VALUE door stays closed on this path —
        // a plain `set %x% = %y%` forwards the binding (Copy shares the lazy
        // raw), so opening the door here would parse a lazily-read file on store and
        // defeat verbatim passthrough. Only the branches that genuinely need content
        // (a Properties write, a forced-type conversion) open it below.
        var name = await Name.Value();

        // The Name slot must NAME a thing. A value typed as something other than
        // `variable` (a string-typed literal) declines creation — variable.Create
        // fails the Name binding (CreateVariableDeclined) and answers null. Surface that
        // decline instead of NRE'ing on a null name below.
        if (name == null)
            return Context.Error(Name.Error
                ?? new global::app.error.@this("variable.set: Name did not resolve to a variable.", "CreateVariableDeclined", 400));

        // `set default` writes only where nothing is — a setting included (%!build.setting.cache% holds its
        // class's default, or this run's value).
        var isDefault = (await Default.Value())?.IsTruthy() == true;
        if (isDefault)
        {
            var existing = await name.Start(Context);
            if (existing.IsInitialized)
                return existing;
        }

        // The value as the step gave it, read once, here: a reference the Data it names, unread (a whole variable that
        // holds nothing is nothing to assign: VariableNotFound); any other value itself, unopened. What it gives is what
        // flows on.
        var value = Value.IsVariable && await Value.Given() is { } data ? data : Value;
        if (!value.Success) return value;

        // An omitted `as` clause is an EMPTY slot, not C# null — it holds the null item, which is not truthy. With no type,
        // just set the data. Data flows: bind what was given under the target name, without inspecting or computing it
        // (no .Value). A template renders on its own door at read; a literal is itself. The variable writes itself: a
        // bare name rebinds, `%x.a%` sets a member, `%x!cost%` the binding's Properties, `%!llm.setting.cache%` a
        // setting's option for this run.
        var typeValue = await Type.Value();
        if (typeValue == null) return await name.Set(Binding(name, value), Context);

        // What an event gave in the place of the action before this one is kept as it is: the type is the one that action's
        // own answer has. It lies on the frame both stand in.
        if (__action.IsAnswer && Context.call.Current?.Caller?.GetItem<data.@this>() is { } given && ReferenceEquals(given.Peek(), value.Peek()))
            return await name.Set(Binding(name, value), Context);

        // Forced type via [Type]: the type makes the value. Conversion failure surfaces as Data.Error (Success=false) —
        // nothing is written in that case, so the binding stays whatever it was. For primitives this is straight coercion
        // ("42" → 42); for json, the string parses into a dict, which is what enables `convert %json% from json` followed
        // by foreach over the result.
        //
        // Strict-kind is enforced at THREE genuinely different times — they are NOT redundant, each catches a case the
        // others can't see:
        //   1. Validate (above) — a literal value, at BUILD time.
        //   2. the IKindValidatable probe below — a %var% value resolved at RUN time.
        //   3. the IStrictKindEnforcer load seam below — byte-backed values, at MATERIALIZATION.

        // The Type value reads through the `type` reader, so it materializes as the type entity itself
        // ({name, kind?, strict?} → type.@this). A bare type-name (raw string) still names a type by name. The developer
        // named the type — an unknown name is their error, answered as plang's.
        var typeName = (typeValue as global::app.type.@this)?.Name ?? typeValue.ToString()!;
        var answer = await Context.App.type.Get(typeName, Context);
        if (!answer.Success || await answer.Value() is not { } entity)
            return Context.Error(
                new global::app.error.ServiceError($"Unknown type '{typeName}'", "UnknownType", 400));
        // The declared type through the types: its item class, its kind canonicalised (`markdown` → `md`, `jpeg` →
        // `jpg`). The declared type object is the program's (shared by every run), so a changed kind is this run's own
        // type object.
        var type = typeValue is global::app.type.@this declaration ? Context.App.type.list[declaration, Context] : entity;
        var targetType = type.ClrType;

        // A value that already is the declared type is kept as it is (`%!data%` is the Data it names), never read and
        // never converted: a file stays the file, unread, and is no new birth. Only a value that isn't the type is opened
        // and converted below (a re-kind and a strict declaration go on too). A type that says what is in a value always
        // looks: a field may have been set since the value was made.
        if (!type.Strict && !type.IsShaped && value.Peek() is { IsNull: false } item && item.Is(type)
            && (type.kind.IsEmpty || string.Equals(item.Type.kind.Name, type.kind.Name, StringComparison.OrdinalIgnoreCase)))
            return await name.Set(Binding(name, value), Context);

        // Kind-derivation and the strict probe read the IN-MEMORY value only: a raw-backed (unparsed) value contributes
        // null — deriving a kind from content would force the parse the verbatim fast-path below exists to avoid. Content
        // is read (door opened) only for a value that isn't the declared type. The value says whether it is its own
        // answer yet (IsFinal): one that isn't is read only where it must be.
        var unread = value.Peek() is { IsFinal: false };
        object? sourceValue = unread ? null : await value.Value();
        // The value as it is — what the declared type is handed to make itself from.
        object? converted = sourceValue;
        // The strict probe below reasons over the raw CLR face (ctor matching, magic-byte sniffing) — a born-typed
        // text/binary leaf presents its backing to it.
        if (sourceValue is global::app.type.item.text.@this st) sourceValue = st.Clr<string>();
        else if (sourceValue is global::app.type.item.binary.@this sb) sourceValue = sb.Value;

        if (targetType == null)
            return Context.Error(
                new global::app.error.ServiceError($"Unknown type '{type.Name}'", "UnknownType", 400));

        // Strict kind enforcement at runtime — for `%var%` paths Validate deferred to here. When the resolved CLR type
        // implements IKindValidatable and Strict is true, sniff the value. We construct a sample instance using the raw
        // value as the first ctor argument (image's primary ctor takes byte[]); a type without a fitting ctor is treated
        // as "no probe available".
        if (type.Strict && !type.kind.IsEmpty
            && typeof(global::app.data.IKindValidatable).IsAssignableFrom(targetType))
        {
            var probe = TryInstantiateValidator(targetType, sourceValue);
            if (probe is global::app.data.IKindValidatable v)
            {
                var (ok, actual) = v.ValidateKind(sourceValue!, type.kind.Name);
                if (!ok)
                    return Context.Error(
                        new global::app.error.ServiceError(
                            $"Strict kind mismatch: declared {type.Name}/{type.kind}"
                            + (actual != null ? $" but content is {actual}." : "."),
                            "StrictKindMismatch", 400));
            }
        }

        // The value is ALREADY a raw-backed Data of the declared type — a lazy read assigned via `write to %var%`
        // (file.read/channel.read stamp {table,csv}/{object,json} and the same stamp lands here). Store it as-is so it
        // stays lazy: scalar %var% remains the raw source form and verbatim passthrough holds. Re-materializing would
        // parse it on store and defeat the whole lazy path.
        if (unread && !type.IsShaped && value.Type is { } vt
            && string.Equals(vt.Name, type.Name, StringComparison.OrdinalIgnoreCase)
            && string.Equals(vt.kind.Name, type.kind.Name, StringComparison.OrdinalIgnoreCase) && vt.Is(type))
            return await name.Set(Binding(name, value), Context);

        if (unread) converted = await value.Value();
        if (!value.Success) return value;

        // The value composes the declared type as a facet under a DIFFERENT name (an image has-a path, so an image bound
        // to a `path` slot satisfies `path`) — keep its own richer type; downgrading would drop the bytes. Same-name is
        // excluded so `as text/md` over `{text}` (and strict) still applies. Ask the VALUE — its type history answers "an
        // image is-a path" from the "path" entry it was born with (no CLR-inheritance lattice on the type entity).
        var keepAsIs = !type.IsShaped && value.Type != null
            && !string.Equals(value.Type.Name, type.Name, StringComparison.OrdinalIgnoreCase)
            && value.Is(type);

        // `as <type>` is a converter: the TYPE makes a value of itself (kind-aware), and a value converted to another type
        // is born — its type's on.create fires (a before may refuse or answer instead). A byte-backed family (image) keeps
        // a literal path-string — the Type entity carries the declared meaning and the value loads later. "Already the
        // target" is asked of the PLANG type, not the C# class: a text IS an item in C#, so a literal declared
        // {item, kind: json} would never reach type.Create and would stay text. Is reads the kind (a text is an item but
        // not {item, json}), so a format-typed literal is re-typed through the type's own kind-aware birth (the kind
        // decides eager vs lazy).
        var made = false;
        if (!keepAsIs && converted != null && (type.IsShaped || !value.Is(type)))
        {
            // converted is a materialized leaf, so this re-types eagerly. A value the type can't be read from is refused; any
            // other exception is plang's own error, and goes on as one.
            try
            {
                var born = await type.Create(converted, Context, name);
                if (!born.Success || born.Handled) return born;
                made = true;
                // a dict, a list or a record that isn't the type is one the type makes nothing of (asked by name: a kind
                // that differs is the strict check's, below). As text it is what
                // the text writer writes for it, as a template it stands in shows it; as any other type it can't be made.
                // An image has no text, and the error says how to have its bytes as one.
                if (born.Peek() is { IsLeaf: false } structure && !structure.Type.Is(type.Name))
                {
                    var isText = targetType == typeof(global::app.type.item.text.@this) && type.kind.IsEmpty;
                    if (!isText || structure.Type.Is("image"))
                        return Context.Error(new global::app.error.@this(
                            $"cannot make a '{type}' from a {structure.Type.Name} value"
                            + (isText ? ": `as base64` gives its bytes as text" : ""), "TypeConversionFailed", 400));
                    var writer = new global::app.type.item.text.Writer(
                        (await Context.Setting.Get<global::app.setting.@this>()).Culture, global::app.View.Out, Context);
                    await structure.Output(writer);
                    converted = writer.Answer(type);
                }
                else converted = born.Peek();
            }
            catch (System.FormatException refused) { return Refused(refused.Message); }
            catch (System.Text.Json.JsonException refused) { return Refused(refused.Message); }

            data.@this Refused(string why) => Context.Error(new global::app.error.@this(why, "TypeConversionFailed", 400));
        }

        // The converted value already carries its type — held in a Data directly (no reflective Data<T> mint), made under
        // the variable's own name, so it is written as made. A value the type made is held as the type made it (a dict with
        // a secret inside, as text, is a secret), and keepAsIs keeps the value's own richer type.
        var typedData = new data.@this(name.Code.Root.Name, converted, keepAsIs || made ? null : type, context: Context);

        // Strict kind for a reference fundamental rides WITH the value to its load seam: a strict kind is validated when
        // the bytes materialize, and a mismatch throws. An already-loaded value (read-lift, raw bytes in hand) validates
        // now; a lazy path-backed value defers — its own load enforces (e.g. image.BytesAsync throws on mismatch). Raw
        // byte[] slots are handled separately above via the IKindValidatable probe. The value is reached as it is in
        // memory, never opened: opening a path-backed image would load its bytes here.
        if (type.Strict && !type.kind.IsEmpty
            && typedData.Peek() is global::app.data.IStrictKindEnforcer enforcer)
        {
            enforcer.RequireStrictKind(type.kind.Name);
            if (enforcer.CheckStrictKind() is { ok: false } mismatch)
                return Context.Error(
                    new global::app.error.ServiceError(
                        $"Strict kind mismatch: declared {type.Name}/{type.kind}"
                        + (mismatch.actualKind != null ? $" but content is {mismatch.actualKind}." : "."),
                        "StrictKindMismatch", 400));
        }

        // Properties carry per-Data result metadata (test.report's summaryFail, condition.if's branchIndex, etc.) that
        // downstream %var!prop% navigation depends on: the forced-type value is a fresh Data, so they are carried onto
        // it
        if (value.HasProperties)
            foreach (var p in value.Properties)
                typedData.Properties[p.Key] = p.Value;
        return await name.Set(typedData, Context);
    }


    /// <summary>A sample of <paramref name="targetType"/> made from the raw value, for the strict kind check to ask — by the
    /// first constructor that takes it; null when none does.</summary>
    private static object? TryInstantiateValidator(System.Type targetType, object? rawValue)
    {
        if (rawValue == null) return null;
        foreach (var ctor in targetType.GetConstructors())
        {
            var ps = ctor.GetParameters();
            if (ps.Length == 0) continue;
            if (!ps[0].ParameterType.IsAssignableFrom(rawValue.GetType())) continue;
            var args = new object?[ps.Length];
            args[0] = rawValue;
            for (int i = 1; i < ps.Length; i++)
                args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue
                    : ps[i].ParameterType == typeof(string) ? string.Empty : null;
            // a constructor that takes the value and throws is the value refused — it bubbles
            return ctor.Invoke(args);
        }
        return null;
    }

}
