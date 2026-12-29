using System.Text;
using Base = PLang.Generators.Emission.Property.@this;

namespace PLang.Generators.Emission.Property.Data;

/// <summary>
/// Emits a parameter property whose declared type is Data&lt;T&gt; or plain Data
/// (Data&lt;object&gt;-equivalent). The property is a plain <c>init</c> auto-property;
/// Resolve() decodes the .pr parameter into a local and binds it via the object
/// initializer. Inline C# composition (prebound) sets the params it needs; the
/// field-initializer fallback covers an absent slot.
/// </summary>
public sealed record @this(
    string Name,
    string TypeName,
    bool IsNullable,
    bool IsPlainData,    // true when declared as `Data.@this` (no <T>)
    string? InnerType,    // T inside Data<T>; null for plain Data
    string? DefaultValue, // [Default(...)] literal expression; null when absent
    bool IsSensitive,    // [Sensitive] — masks PrValue/FinalValue in __SnapshotParams
    bool IsName,  // T : app.type.item.variable.IName — the slot names a variable, never judged as a literal
    bool IsWhole, // [Whole] — the Data is taken as it is, a failed one included (no short-circuit on failure)
    bool IsNotNull = false, // [IsNotNull] — given by nobody, or a null, the step stops (ValueRequired)
    bool IsInput = false,   // [Input] — a step that names no destination writes the answer back here
    bool IsImplied = false, // [Implied] — the step may give its text in other words
    bool Binds = false,     // [Binds] — what it holds is bound on a moment, not started where it is held
    bool Records = false,   // [Records] — its elements are records, each a name, a type and a value
    string? DefaultType = null) // the C# type [Default] is written in; null when absent
    : Base(Name, TypeName)
{
    /// <summary>This option's row in what the class says its options are (<c>ICodeGenerated.Property</c>): only what it
    /// has is written, the rest is the row's own default.</summary>
    public void EmitRow(StringBuilder sb)
    {
        var type = IsPlainData ? "Context.App.type.list[\"item\"]" : $"Context.App.type.list[typeof({InnerType})]";
        sb.Append($"            new global::app.type.property.@this {{ Name = \"{Name}\", Type = {type}");
        if (IsNullable) sb.Append(", Nullable = true");
        if (DefaultValue != null) sb.Append($", Default = {RowDefault(type)}");
        if (IsInput) sb.Append(", IsInput = true");
        if (IsImplied) sb.Append(", IsImplied = true");
        if (Binds) sb.Append(", Binds = true");
        if (Records) sb.Append(", Records = true");
        sb.AppendLine(" },");
    }

    // The row's default: as [Default] is written, in its own C# type; a choice's is born by the choice, so it names
    // itself, never its number or a bare string. A type's own default is asked of the type.
    private string RowDefault(string type)
        => DefaultType == null ? DefaultValue!
            : InnerType?.StartsWith("global::app.type.item.choice.@this<", System.StringComparison.Ordinal) == true
                ? $"{InnerType}.Create((object)({DefaultType})({DefaultValue}), {type})"
                : $"({DefaultType})({DefaultValue})";

    public override void EmitProperty(StringBuilder sb)
    {
        var nullable = IsNullable ? "?" : "";
        // Optional (`?`) params keep their nullable TYPE but are never actually null.
        // [NotNull] tells flow analysis the truth so `await Mime.Value()` doesn't trip CS8602.
        if (IsNullable)
            sb.AppendLine("    [System.Diagnostics.CodeAnalysis.NotNull]");
        // Backing-free: the `field` keyword's compiler store — no hand-written field, no flag / fallback / reset
        // machinery, and no initializer: each constructor sets it (the context one to its fallback, Resolve's to what
        // it worked out), so a birth makes each parameter's Data once.
        sb.AppendLine($"    public partial {TypeName}{nullable} {Name} {{ get => field!; init => field = value; }}");
        sb.AppendLine();
    }

    /// <summary>The context constructor's line for this parameter: its fallback.</summary>
    public string FallbackAssign => $"{Name} = {Fallback};";

    /// <summary>Resolve's constructor's parameter for this property, and its line.</summary>
    public string ResolvedParameter => $"{TypeName} {Name}";
    public string ResolvedAssign => $"this.{Name} = {Name};";

    /// <summary>Absent-slot value: Uninitialized, or the [Default] literal
    /// born WITH context. The default rides as its raw literal through the (sync) As&lt;T&gt;
    /// door under __ctx — so a context-needing inner type (path) borns its value with a real
    /// context, never through a context-less cast operator.</summary>
    private string Fallback => IsPlainData
        ? $"global::app.data.@this.Uninitialized(\"{ParamName}\", __ctx)"
        : DefaultValue != null
            ? Defaulted("__ctx")
            : $"global::app.data.@this<{InnerType}>.Uninitialized(\"{ParamName}\", __ctx)";

    /// <summary>The [Default] as the slot's Data, born through the slot's type (its <c>Make</c>, as the build freezes
    /// it) — so a default the build froze and one the run falls back on are the same value: a name slot's
    /// <c>item</c> is the variable it names, never a text holding the word.</summary>
    private string Defaulted(string context)
        => $"new global::app.data.@this(\"{ParamName}\", {DefaultRaw}, {context}?.App.type.list[typeof({InnerType})], context: {context}).As<{InnerType}>()";

    /// <summary>The [Default] literal, unwrapped of the inner-type cast so the Data borns it
    /// with context instead of a context-less <c>({T})(literal)</c> operator. For choice&lt;X&gt;
    /// a [Default(X.Member)] arrives as X's underlying value, so keep the <c>(X)</c> cast
    /// (int -&gt; X) — the Data then borns X into choice&lt;X&gt;. A default given by name
    /// (<c>[Default("keccak256")]</c>) rides as the name: the choice makes its member from it, as from a
    /// written value.</summary>
    private string DefaultRaw
    {
        get
        {
            const string ChoicePrefix = "global::app.type.item.choice.@this<";
            return (InnerType != null && InnerType.StartsWith(ChoicePrefix, System.StringComparison.Ordinal)
                    && DefaultValue?.StartsWith("\"", System.StringComparison.Ordinal) != true)
                ? $"({InnerType.Substring(ChoicePrefix.Length, InnerType.Length - ChoicePrefix.Length - 1)})({DefaultValue})"
                : $"{DefaultValue}";
        }
    }

    /// <summary>Local variable name the resolved Data lands in inside Resolve().</summary>
    private string Local => $"__{Name}";


    // ── Raw-args ctor (C# composition): `new request(context, url: …, method: POST)` ──

    /// <summary>camelCase named-arg for the raw-args ctor (Url → url, TimeoutInSec → timeoutInSec).
    /// A C# keyword (Namespace → namespace) is <c>@</c>-escaped so the signature stays valid.</summary>
    public string CtorArg
    {
        get
        {
            var camel = Name.Length > 0 ? char.ToLowerInvariant(Name[0]) + Name.Substring(1) : Name;
            return Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetKeywordKind(camel) != Microsoft.CodeAnalysis.CSharp.SyntaxKind.None
                ? "@" + camel : camel;
        }
    }

    /// <summary>Raw CLR type for the ctor signature — typed for the common cases (string/bool/enum),
    /// <c>object</c> for the rest (the value is boxed → Data → As&lt;T&gt; in the body).</summary>
    public string CtorClrType
    {
        get
        {
            if (IsPlainData || IsName) return IsName ? "string" : "object";
            if (InnerType == "global::app.type.item.text.@this") return "string";
            if (InnerType == "global::app.type.item.@bool.@this") return "bool";
            const string cp = "global::app.type.item.choice.@this<";
            if (InnerType != null && InnerType.StartsWith(cp, System.StringComparison.Ordinal))
                return InnerType.Substring(cp.Length, InnerType.Length - cp.Length - 1);
            return "object";
        }
    }

    /// <summary>Required = a non-nullable value slot with no [Default] (compiler forces the caller to
    /// pass it). Optional otherwise — omitted args resolve through the seam (setting → [Default]).</summary>
    public bool CtorRequired => !IsNullable && !IsPlainData && DefaultValue == null;

    /// <summary>Ctor param fragment: <c>string url</c> (required) or <c>HttpMethod? method = null</c> (optional).</summary>
    public string CtorSignature => CtorRequired ? $"{CtorClrType} {CtorArg}" : $"{CtorClrType}? {CtorArg} = null";

    /// <summary>Ctor body line: wrap the provided arg into the param's Data with __ctx (born-with-context).
    /// An UNSET optional is set to Uninitialized (not the field-init [Default]) so a Seed lets the
    /// seam's setting/[Default] win — the field-init default would otherwise mask "the caller didn't set this".</summary>
    public string CtorAssign
    {
        get
        {
            var wrap = IsPlainData
                ? $"new global::app.data.@this(\"{ParamName}\", {CtorArg}, context: __ctx)"
                : $"new global::app.data.@this(\"{ParamName}\", {CtorArg}, context: __ctx).As<{InnerType}>()";
            if (CtorRequired) return $"{Name} = {wrap};";
            var uninit = IsPlainData
                ? $"global::app.data.@this.Uninitialized(\"{ParamName}\", __ctx)"
                : $"global::app.data.@this<{InnerType}>.Uninitialized(\"{ParamName}\", __ctx)";
            return $"{Name} = {CtorArg} is not null ? {wrap} : {uninit};";
        }
    }

    /// <summary>
    /// Emits this param's resolution inside Resolve(): decode the .pr parameter's
    /// %var%/literal form (async, in this execution's context) into a local. A resolution
    /// failure short-circuits Resolve with the prefixed error. Resolve's own constructor then takes the local.
    /// </summary>
    public override void EmitResolveLocal(StringBuilder sb)
    {
        if (IsPlainData)
        {
            // Plain Data slot — hand over the Data reference as-is. No eager resolve, and no
            // setting layer: a %var%/template resolves lazily on its own door (await Value()),
            // so the action decides (variable.set stores verbatim; a reader renders). Data flows.
            // A C#-composed Seed's set value passes through untouched.
            sb.AppendLine($"        {TypeName} {Local} = (__seed?.{Name} is {{ IsInitialized: true }} __sv{Name}) ? __sv{Name} : __Copy(action, \"{ParamName}\", context);");
            EmitValueRequired(sb);
            // A [Whole] slot takes the Data as it is — its failure is what the action works on, not its answer.
            if (!IsWhole)
                sb.AppendLine($"        if (!{Local}.Success) return (null, __PrefixActionContext({Local}.Error!, action));");
            return;
        }

        // An action param IS the innermost scope of a setting. When the step gives no value, the
        // settings answer this action's option (this run's, then the saved rows — the action's before the
        // module's); a set setting is an initialized Data, an unset one is NotFound → falls on down.
        var settingGet = $"await context.Setting.Get(action, \"{ParamName}\")";

        sb.AppendLine($"        {TypeName} {Local};");
        // The step's row, read once (null when the step doesn't hold it, so an absent row costs nothing): what the
        // cascade below takes, and what a slot with no default answers when it is given but holds nothing. What the step
        // or a setting gives is an option: a read of it that fails stops the step. It is never opened here: one whose
        // variable holds nothing asks its setting and its default itself, when the action reads it.
        sb.AppendLine($"        var __d{Name} = action[\"{ParamName}\"]?.Data(context).Option<{InnerType}>(\"{ParamName}\");");
        // A C#-composed Seed's SET value passes through untouched (no As<T> round-trip); only an
        // UNSET slot falls to the cascade below.
        sb.AppendLine($"        if (__seed?.{Name} is {{ IsInitialized: true }} __sv{Name}) {Local} = __sv{Name};");
        // step value → setting → frozen default (.pr) → [Default]: an explicit setting beats what
        // the build froze; a runtime change of [Default] never does. "Was it given" is presence
        // (HasValue), never truthiness: a written false or 0 is given (list.split's Empty=false stays false).
        sb.AppendLine($"        else if (__d{Name} is {{ HasValue: true }}) {Local} = __d{Name};");
        sb.AppendLine($"        else if ({settingGet} is {{ IsInitialized: true }} __s{Name}) {Local} = __s{Name}.Option<{InnerType}>(\"{ParamName}\");");
        sb.AppendLine($"        else if (action.Default[\"{ParamName}\"]?.Data(context).As<{InnerType}>() is {{ HasValue: true }} __f{Name}) {Local} = __f{Name};");
        if (DefaultValue != null && !IsNullable)
            sb.AppendLine($"        else {Local} = {Defaulted("context")};");
        else if (IsNullable || IsNotNull)
            sb.AppendLine($"        else {Local} = global::app.data.@this<{InnerType}>.Uninitialized(\"{ParamName}\", context);");
        else
        {
            // required: one the step, the settings and the build all leave out is why the step stops
            sb.AppendLine($"        else if (__d{Name} is null) return (null, action.Refusal(\"{ParamName}\")!);");
            sb.AppendLine($"        else {Local} = __d{Name};");
        }
        EmitValueRequired(sb);
        sb.AppendLine($"        if (!{Local}.Success) return (null, __PrefixActionContext({Local}.Error!, action));");
        // a null C# composed the action with, or one a setting holds, is the default
        if (DefaultValue != null)
            sb.AppendLine($"        else if ({Local}.Peek() is global::app.type.item.@null.@this) {Local} = {Defaulted("context")};");
    }

    // An [IsNotNull] slot, asked as it was worked out, whoever gave it: one nobody gave, or a null. A Data C# composed the
    // action with is C#'s to answer for.
    private void EmitValueRequired(StringBuilder sb)
    {
        if (!IsNotNull) return;
        sb.AppendLine($"        if (__seed?.{Name} is not {{ IsInitialized: true }} && (!{Local}.IsInitialized || {Local} is {{ Success: true, HasValue: false }}))");
        sb.AppendLine($"            return (null, new global::app.error.ServiceError(\"'{ParamName}' must have a value\", __step, \"ValueRequired\", 400));");
    }

    /// <summary>
    /// A slot whose literal can be judged: every typed slot but plain Data, a name slot and the
    /// open <c>item</c> slot (which takes anything). A slot typed by the program's own structure
    /// needs no exemption — it holds an action its reader already built (opening it passes
    /// through) or a variable (skipped at run of Parse).
    /// </summary>
    private bool IsLiteralSlot => !IsPlainData && !IsName && InnerType != null
        && InnerType != "global::app.type.item.@this";

    public override void EmitParse(StringBuilder sb)
    {
        if (!IsLiteralSlot) return;
        // A template or a variable is unknown at build (judging must not resolve); an absent
        // optional slot has nothing to judge. The typed view's own door is the verdict, asked without stopping
        // (Given), so every slot is judged: a decline lands on the view (Success false, the type's reason in Error).
        // A key of a type whose values are selected (a goal's name) is selected at run — the one it names may be
        // built later, and only the run knows its caller. Whether the slot holds one shows once it is read, through the
        // untyped door, which selects nothing: a copy's first, which stops nothing either, then the slot's own, so the
        // slot holds what was read.
        sb.AppendLine($"        var __judged{Name} = !{Name}.HasVariable && {Name}.Peek() is {{ IsNull: false }} and not global::app.type.item.variable.@this;");
        sb.AppendLine($"        if (__judged{Name} && {Name}.IsSelected)");
        sb.AppendLine("        {");
        sb.AppendLine($"            var __key{Name} = {Name}.Copy();");
        sb.AppendLine($"            await __key{Name}.Value();");
        sb.AppendLine($"            __judged{Name} = !__key{Name}.Success;");
        sb.AppendLine($"            if (!__judged{Name}) await ((global::app.data.@this){Name}).Value();");
        sb.AppendLine("        }");
        // A decline of a value written in another type than its slot's is a program built against an older catalog:
        // rebuild. The row judged is the one the cascade used: the step's own, else — when no setting sits above it —
        // the default the build froze. One in the slot's own type, or a setting's, is a bad value.
        sb.AppendLine($"        if (__judged{Name} && await {Name}.Given() is {{ Success: false }})");
        sb.AppendLine("        {");
        sb.AppendLine($"            var __slot{Name} = Context.App.type.list[typeof({InnerType})];");
        sb.AppendLine($"            var __row{Name} = __action?[\"{Name}\"] ?? (__action != null && !(await Context.Setting.Get(__action, \"{ParamName}\")).IsInitialized ? __action.Default[\"{Name}\"] : null);");
        sb.AppendLine($"            __declined.Add(__row{Name} != null && !__row{Name}.Type.Is(__slot{Name})");
        sb.AppendLine($"                ? new global::app.error.@this(");
        sb.AppendLine($"                    $\"{{__action!.Module}}.{{__action.Name}} was built when {Name} was a {{__row{Name}.Type.Name}}; it is a {{__slot{Name}.Name}} now — rebuild the goal\",");
        sb.AppendLine($"                    \"Stale\", 400)");
        sb.AppendLine($"                : new global::app.error.@this(");
        sb.AppendLine($"                    $\"property '{Name}' cannot be a {{__slot{Name}}} — {{{Name}.Error?.Message ?? \"the value was declined.\"}}\",");
        sb.AppendLine($"                    \"PropertyValue\", 400));");
        sb.AppendLine("        }");
    }

    public override void EmitCheck(StringBuilder sb)
    {
        if (!IsLiteralSlot) return;
        // A whole %variable% the store holds a value for is opened through the typed view — the
        // run's door, asked without stopping; a variable the store doesn't know, or holds as a typed null, is unknown.
        sb.AppendLine($"        if ({Name}.Peek() is global::app.type.item.source {{ IsVariable: true, Raw: var __ref{Name} }} __source{Name}");
        sb.AppendLine($"            && !{Name}.IsSelected");
        sb.AppendLine($"            && await __source{Name}.Get(Context) is {{ IsInitialized: true }} __known{Name} && __known{Name}.Peek() is {{ IsNull: false }}");
        sb.AppendLine($"            && await {Name}.Given() is {{ Success: false }})");
        sb.AppendLine($"            __declined.Add(new global::app.error.@this(");
        sb.AppendLine($"                $\"property '{Name}' is {{__ref{Name}}} ({{__known{Name}.Type}}), which can't be a {{Context.App.type.list[typeof({InnerType})]}} — {{{Name}.Error?.Message ?? \"the value was declined.\"}}\",");
        sb.AppendLine($"                \"PropertyType\", 400));");
    }

    public override void EmitSnapshotEntry(StringBuilder sb)
    {
        // TypeName comes from the type system — no quote/backslash escapes needed.
        var declaredType = TypeName.Replace("global::", "");
        // Diagnostic snapshot reads the param's current rung (Peek — no resolve, no
        // await) since there is no public sync .Value door; the value door is async.
        var prValueExpr = IsSensitive
            ? "__pr?.Value != null ? \"******\" : null"
            : "__pr?.Value";
        // The instance is always fully populated (every param is bound at construction),
        // so the final value reads straight off the property. Sensitive params mask a
        // present value; a null inner value reports null (accessed-and-null, not redacted).
        var finalValueExpr = IsSensitive
            ? $"({Name}.Peek() != null ? (object?)\"******\" : null)"
            : $"(object?){Name}";
        sb.AppendLine($"        {{");
        sb.AppendLine($"            var __pr = __action?[\"{Name}\"] ?? __action?.Default[\"{Name}\"];");
        sb.AppendLine($"            __list.Add(new global::app.error.ParamSnapshot {{");
        sb.AppendLine($"                Name = \"{Name}\",");
        sb.AppendLine($"                DeclaredType = \"{declaredType}\",");
        sb.AppendLine($"                PrValue = {prValueExpr},");
        sb.AppendLine($"                PrType = __pr?.Type?.Name,");
        sb.AppendLine($"                FinalValue = {finalValueExpr},");
        sb.AppendLine($"                WasAccessed = true");
        sb.AppendLine($"            }});");
        sb.AppendLine($"        }}");
    }
}
