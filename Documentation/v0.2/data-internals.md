# Data Internals & Source Generator

> Part of the App architecture notes — index in [`good_to_know.md`](good_to_know.md).

## Data.Diff — Structural JSON Diff

`Data.Diff(other)` compares two Data objects by serializing both to JSON and walking the tree. Returns a Data whose Value is a dictionary with:
- `match` (bool) — whether the two objects are structurally equal
- `fields` — per-field comparison results (for objects)
- `items` — per-element comparison results (for arrays)
- `missingFields` / `extraFields` — fields present in one but not the other

Comparison rules:
- Numbers compared as `decimal` to avoid int/long/double boxing mismatches
- Keys are case-insensitive
- Null and missing (Undefined) are treated as equivalent
- Strings compared with `StringComparison.Ordinal`

Used by the builder eval runner to compare `.pr` output against `.golden` files.

---

## Identity — a value that compares by its key

`Identity` (`PLang/app/module/identity/type/identity.cs`) is an item: a name, a public key, a creation time and, for the app's own, its private key (`[Store, Sensitive]`, saved in the identity row). Two identities are the same when their public keys are, exactly; a text on either side of `is` is read as a key. Written as text it is the public key. The app's identities are a list of their own type, held by the identity setting, the first the one the app signs as, archived ones in its `Archived`. An actor's identity is asked, `actor.Identity(context)`, never stored on the actor.

---

## Source Generator — OBP shape and incremental cache

`PLang.Generators/` mirrors the per-folder `@this` convention used by the runtime. Entry point is `PLang.Generators/this.cs` (`IIncrementalGenerator`); below it the work splits into Discovery (Roslyn boundary) and Emission (string output):

```
PLang.Generators/this.cs                — IIncrementalGenerator entry, source-output stage
  ├ Discovery/this.cs                   — IsActionPartialClass predicate, GetActionClassInfo, BuildProperty factory
  └ Emission/
      ├ Action/this.cs                  — per-handler emitter (shell + ExecuteAsync + __SnapshotParams)
      └ Property/
          ├ this.cs                     — abstract record (EmitProperty, EmitSnapshotEntry)
          ├ Data/this.cs                — Data<T> / plain Data
          ├ Code/this.cs                — [Code]
          └ Legacy/this.cs              — raw-scalar (transitional)
```

**Per-property polymorphism.** `Discovery.BuildProperty` picks one of the three Property leaves per declared property and packs primitive fields into the leaf's record. `Emission.Action.@this` consumes `ActionClassInfo` and dispatches via `ActionProperty.EmitProperty(sb)` / `EmitSnapshotEntry(sb)` — the leaves know their own emission shape.

**Incremental cache stability.** Roslyn's `IIncrementalGenerator` caches by **structural** equality on pipeline outputs. `List<T>` uses reference equality, so two lists with identical contents miss the cache on every recompile. `EquatableArray<T>` (in `PLang.Generators/EquatableArray.cs`) wraps `T[]` with element-wise `Equals`/`GetHashCode`. `ActionClassInfo` is a `record` with `EquatableArray<PropertyBase>`, `EquatableArray<string>`, `EquatableArray<RawScalarValidation>`, `EquatableArray<DiagnosticInfo>` — **no `IPropertySymbol` references leak in**, all fields are primitives. Result: if two compilations produce semantically identical class info, Roslyn reuses cached emission output.

Tracking-name constants (`ActionInfoTrackingName`, `ActionInfoFilteredTrackingName`) on `PLang.Generators.@this` exist so `IncrementalCacheTests` can drive `CSharpGeneratorDriver.WithTrackingName(...)` and assert pre-Where vs post-Where step reuse — a regression of "ActionClassInfo no longer value-equal" is caught by the test.

**Test alias clash with namespace generation.** `PLang.Tests/GlobalUsings.cs` declares heavily-used type aliases:

```csharp
global using Data = global::app.data.@this;
global using Variables = app.variable.@this;  // alias name kept for `%var%`-bag readability
```

Do NOT create test namespaces matching these alias names — `PLang.Tests.app.data` or `PLang.Tests.app.variables` namespaces shadow the type alias for all sibling test files (`CS0118: 'Data' is a namespace but is used like a type`). File-level `using Data = ...` cannot override (CS1537 against the global, and the namespace still wins at sibling scope). Convention: when a test folder mirrors `PLang/app/data/` or `PLang/app/variable/`, use the `*Tests` suffix on the folder/namespace (`PLang.Tests/app/DataTests/`, `PLang.Tests/app/VariablesTests/`). Same applies to any future global alias whose name is also a directory under `PLang/app/`.

---

## Action property kinds (PLNG001 build-time gate)

Action handler properties are constrained at build time. `Discovery.IsValidActionProperty` accepts only:

- **`Data<T>` / `Data`** — the standard form. Resolution flows through `Action.GetParameter(name, context).As<T>(Context)` lazily on first read.
- **`[Code] T`** — eagerly populated from `app.Code.Get<T>()` at the start of `ExecuteAsync`. Used for pluggable infrastructure (HTTP, signing, LLM).

Anything else fails the build with `PLNG001: Property '{0}' on action '{1}' must be Data<T> or [Code]. Raw scalars are not permitted.` The diagnostic carries the full identifier span so IDE squiggles underline the property name, not a one-character mark.

**Why the gate exists.** The pre-v4 generator handled raw `partial string` / `partial int` / etc. with bespoke logic per kind — 700 lines of conditionals, hard to extend, easy to break. PLNG001 narrows the surface so emission lives on two Property leaves with one shape each (`Emission/Property/Data` and `Emission/Property/Code`). The Legacy emitter and `[VariableName]` attribute that bridged this in v4–v6 are gone as of `runtime2-generator-obp` v7.

---

## `app.variable.Variable` — the variable-name carrier

`Variable` is a record (`Name`, `RawValue`, `WasPercentWrapped`) used as the wrapped type in `Data<Variable>` for action parameters that *name* a variable rather than carry its value (write targets, read-by-name lookups: `variable.set`, every `list.*`, `loop.foreach` ItemName/KeyName). It implements `IRawNameResolvable`, a marker that tells `Data.AsT_Impl` to skip its `%var%` substitution branch and call `Variable.Resolve(raw, ctx)` directly. Both `value="%x%"` and bare `value="x"` slot forms collapse to `Variable { Name = "x" }` — symmetric, and works even when the named variable doesn't yet exist (e.g., `set %x% = 5` creating x for the first time).

**Why it exists.** Before this change, `[VariableName] string` was a transitional carve-out for slots whose value the source generator strips `%` from rather than resolving. `Data<Variable>` is the typed form: same payload, but lives in the same OBP shape as every other handler property (`Data<T>`), and provenance attaches at the wrapper level (`Data<Variable>.Signature`) for future signing without a third API shape.

**Implicit string conversion gotcha.** `Variable` defines `static implicit operator string(Variable v) => v.Name`, so `string s = name.Value` works. But `var s = name.Value` infers `Variable`, not `string`. If you need a string-typed local, write `string s = name.Value;` (or extract `.Name` explicitly). The implicit conversion fires at method-call boundaries — `Variables.Get(name.Value)` and `Variables.Set(name.Value, …)` read naturally. For string interpolation, `ToString() => Name` covers it: `$"variable '{name.Value}' missing"` prints the canonical name, not the synthesized record format.

**Nullable variant.** `loop/foreach.cs` `ItemName` / `KeyName` are intentionally nullable. Use `name?.Value?.Name ?? default` because `?.Value` returns `Variable?` which doesn't chain through the implicit operator.

**`WasPercentWrapped`.** Records whether the slot was `%x%` or bare `x` on the wire. Not load-bearing today — surfaces the LLM-emission shape for a future build-time validator that warns on bare-name slot values.

**Missing-name guard (v8).** Non-nullable `Data<Variable>` slots (and any future `Data<T>` where `T : IRawNameResolvable`) get a generator-emitted pre-`Run()` validation that fires `MissingRequiredProperty` ServiceError when the parameter is absent or its `.Value == null`. Plumbed Discovery → `ActionClassInfo.RequiresRawNameResolvable` → `Emission/Action/this.cs` (mirrors `[IsNotNull]`). Closes the silent-NRE path the implicit `string` operator would otherwise take. The `foreach` ItemName/KeyName are skipped via the `!p.IsNullable` filter — those slots are intentionally permissive. Empty-string slot values (`Name = ""`) currently pass the guard (`?.Value == null` is the literal check); pre-v7 surfaced this via `string.IsNullOrEmpty(...)`. Tightening is a noted optional follow-up — not blocking, sits inside the signed-`.pr` trust boundary.

**An action that reads a variable by its name.** The dispatch's never-set check passes a name slot by (`property.IsName`), so a new action that reads through one asks the variable itself: `Use<TAs>` to read what it holds, `Change<TAs>` to change it (both answer `VariableNotFound` for a variable never set), or `Missing` before `Start`, as `variable.get` does. A bare `Start` asks nothing and answers not-initialized. An action that writes, or that asks whether the variable exists, asks nothing.

---

## `Data.As<T>` — cycle, depth, ServiceError contract

`Data.As<T>(context)` is the v4 resolution entry point. Three guards plus a `ServiceError` contract; both halves matter for handler correctness.

### The two ServiceError keys

| Key | Status | Trigger | Source |
|-----|--------|---------|--------|
| `VariableResolutionCycle` | 400 | A `%var%` references itself transitively (e.g. `%a%="%b%", %b%="%a%"`) | `[ThreadStatic] HashSet<string>` exact-match cycle detection in `AsT_Impl` |
| `ResolveDepthExceeded` | 400 | An *expanding* chain produces a new string at each level past `ResolveDepthLimit = 32` | Depth check inside the cycle's try/finally |

The HashSet alone misses expanding cycles — `%a%="X-%b%", %b%="Y-%a%"` produces a fresh string each level (`"X-Y-X-Y-..."`), so HashSet membership never trips. Real handler chains go 1–5 levels deep; matrix tests exercise 5 (see `AsT_DeepChain_5Levels_ResolvesCorrectly`). The cap is well above any legitimate use.

### The dual capture pattern (don't break either half)

Generated `Data<T>` getters resolve lazily on first read. When `As<T>` returns `FromError(ServiceError)` for a cycle/depth trip, the FromError-Data lives on the backing field with `.Value = default(T)`. A handler `Run()` body that reads `.Value` proceeds with a default, **masking the resolution error**.

The fix is two-part. Generated emission carries both:

```csharp
// (1) In each Data<T> getter — capture the error as the property is touched:
get {
    if (__Body_backing == null) {
        __Body_backing = __ResolveData("body").As<string>(Context);
        if (!__Body_backing.Success) __resolutionError = __Body_backing;
        __Body_set = true;
    }
    return __Body_backing!;
}

// (2) In ExecuteAsync — surface AFTER Run() completes:
if (__resolutionError != null) return __resolutionError;
var __runResult = await Run();
if (__resolutionError != null) return __resolutionError;
return __runResult;
```

The pre-Run check catches eager-validated raw scalars (Legacy emission writes `__resolutionError` before Run too). The post-Run check catches Data<T> getters that fired *during* Run — which is the common case. **Removing either half re-introduces the silent-default bug.** The auditor's first attempt at this fix proposed (1) only; that was dead code without (2).

### Action-destination carve-out

When `T` is `Action.@this` or `IEnumerable<Action.@this>`, `AsT_Impl` skips the variable walk entirely. Sub-actions hold raw `%var%` strings for *deferred* resolution at their own dispatch — resolving them at outer dispatch would prematurely substitute everything inside the action graph.

### `.Value` is raw

`Data.Value` returns the raw stored value (factory-resolved if any, but never `%var%`-substituted). Substitution happens only inside `As<T>(context)`. Each `As<T>` call resolves freshly against the current variable store — there is nothing to cache and nothing to invalidate. Caching, if any, lives on the caller (e.g. the generator's per-property backing field).

---

## `Action.GetParameter` — pure parameter lookup

```csharp
public Data GetParameter(string name, Actor.Context context);
```

Walks `Parameters` first, falls back to `Defaults`, returns `Data.NotFound(name)` when missing. **Pure lookup — no resolution side effects.** Resolution lives in `Data.As<T>(context)`.

Why the `context` parameter even though the lookup is context-free today: contract symmetry with `As<T>(context)`. Both names "reach into the parameter graph" — a future variant that resolves on lookup (e.g. for handlers that want the resolved Data immediately) keeps the same signature. The hook is cheap; renaming the API later is not.

**Within the source generator**, handlers call `__ResolveData(name)` which delegates to `GetParameter` and stamps the Data's `Context`. From outside, callers (e.g. tests composing actions directly) call `GetParameter` themselves and pipe through `As<T>`.

---

## `ICodeGenerated.SnapshotParams` — default-impl interface method

`ICodeGenerated` declares `List<ParamSnapshot> SnapshotParams() => new();` with an interface default impl. The generator emits a per-handler override that walks each declared property and produces a `ParamSnapshot` (delegating to `EmitSnapshotEntry` on the corresponding `Property` leaf).

**Don't implement `SnapshotParams` by hand.** Same reason handlers don't write `: ICodeGenerated` — the generator owns this surface. The default-impl exists so handlers without parameter properties (e.g. simple infrastructure actions) compile cleanly without a generated override.

`App.Run` calls `handler.SnapshotParams()` from its catch block (and from the success-with-error path) and stamps the result onto `Error.Params` if not already populated. The generator no longer attaches snapshots inside generated `ExecuteAsync` — that responsibility moved to `App.Run` in v4 Phase 3 so all dispatch paths get consistent error context.

---

## Data identity preservation — `As<T>` four wrap rules

`Data.As<T>(context)` does not always allocate. It applies four rules (architect/v1/plan.md §Phase 2; `app/data/this.cs` `WrapAs<T>`):

1. **Same-type fast path** — `this is Data<T>` and `.Value is T` → return `this`. No allocation.
2. **Variance fast path** — `value is T` and `IsPlangAssignable(T, value.GetType())` → new `Data<T>` whose `.Value` is the same reference (cast-only). `Properties` aliased from `this`.
3. **Cross-type with conversion** — converted `.Value`, state aliased. `T == IEnumerable` delegates to `Data.AsEnumerable()` so the string-not-iterable rule has one source of truth.
4. **Conversion failure** — `Data<T>.FromError(error)` sentinel; nothing aliased. The post-Run resolution check (see *Resolution semantics* in `data-generic-design.md`) surfaces it.

Aliasing means the four state slots are list refs shared between source and view: `wrapped.Properties.Set(...)` is visible through `source.Properties`; subscribers added to either side fire from either side. Removing any of the four alias assignments in `ConstructWrap<T>` is a silent regression — `--debug.setting={"variables":[...]}` watches and `condition.if`'s `branchIndex` (attached to the result Data via `Properties`) both depend on this.

**Where it lives**: `app/data/this.cs` — `WrapAs<T>` is the dispatch; `ConstructWrap<T>` is the per-rule constructor. Plain `Data` slots bypass `As<T>` entirely via `AsCanonical` (next entry).

---

## `AsCanonical` — plain `Data` slots return the live variable

Handler properties typed as plain `Data` (not `Data<T>`) operate on the *live variable*. The generator emits `__ResolveData(name).AsCanonical(Context)` instead of `As<object>(Context)`. `AsCanonical`:

- **Full match `%var%`** → returns the LIVE variable Data from `Variables.Get(name)`. Mutations to `.Value` on the result IS the variable. `list.add` reads `List.Value as List<object?>`, calls `.Add(...)`, and the live variable sees the change without any explicit write-back.
- **Literal value (no `%`)** → returns `this` (the parameter Data). Same ref.
- **Partial interpolation** (`"hello %x%"`) → fresh `Data` over the interpolated string with the slot Name; state aliased from `this`.
- **Container with nested `%var%`** (list/dict) → walked via `WalkContainerVars`; fresh `Data` with substituted values, state aliased from `this`.
- **Unset `%var%`** → not-initialized `Data` carrying the variable name (so handler diagnostics see "missing %x%", not "missing slot"). That is the answer of a read in C#; in a step the handler doesn't get that far with a variable never set, since the action's dispatch stops it first (`variables.md` "A variable never set"). So `if` and `assert` never read one as null; what they read as null is a missing field.

The walker is shared with `AsT_Impl` so plain `Data` and `Data<T>` resolve nested vars by the same rule. Drift between the two paths bit `set ... type=json` over a list-of-dicts (coder/v2 fix) — the typed path walked containers, the plain path didn't, so handlers reading `Value.Value` saw literal `"%var%"` strings inside.

`Properties` is aliased on the partial/container paths so metadata attached to the slot survives the wrap.

---

## `Variables.Set` — the store announces changes, Properties stay with the Data

When `Variables.Set(dv)` replaces an existing binding under the same name, the store rebinds the
name to the new `Data` and announces it: `OnCreate` (name, value) for a new name, `OnSet` (name,
before, after) for a replacement, `OnRemove` (name) on remove. These are the store's own events,
for any name — the call frame's diff capture and the `--debug.setting={"variables":[...]}` watch listen
there. A `Data` itself carries no subscribers.

**Properties stay with the `Data` instance.** They're metadata about the *value* (e.g. `condition.if`'s `branchIndex`, attached to a step's `!data` Data). A new binding starts with its own `Properties` so stale metadata doesn't bleed across re-bindings.

**Idempotent Set.** The `!ReferenceEquals(prev, dv)` guard means setting the same instance twice is a no-op (no second `OnSet`).

**Raw values rebind too.** `Variables.Set(string, object?)` with a non-Data value mints a new `Data` for the name rather than mutating the bound one, and the store announces it the same way (`OnCreate` / `OnSet`).

---

## `variable.set` is the sole binding-mint site

`app/module/variable/set.cs` owns type inference for user-visible variables. `MintTyped(name, raw, ctx)` switches on the runtime type of the bound value and constructs the right `Data<T>` directly. Hot types (string, bool, int, long, double, decimal, float, DateTime, DateTimeOffset, Guid, byte[], `List<object?>`, `Dictionary<string, object?>`) take the if-chain; cold types fall through to a reflection construction (`typeof(Data<>).MakeGenericType`).

**Mutable refs are snapshot-cloned via JSON roundtrip.** `set %x% = %y%` where `y` is a list/dict mints a `Data<List<object?>>` (or `Data<Dict>`) over a *fresh* container — later mutations of the source do not bleed through. The clone runs through `Data.UnwrapJsonElement` to recursively normalize `List<JsonElement>` (which `JsonSerializer.Deserialize<List<object?>>` produces) into primitives.

**Forced type via `[Type]`** — `set %x% = "42", type=int` calls `TypeMapping.TryConvertTo(value, targetType, ctx)`; conversion failure surfaces as `Data.FromError`, `Variables.Set` is not called, and the binding stays whatever it was. For `type=json`, the value flows through `JsonNode` (`JsonObject` implements `IDictionary<string, JsonNode?>`, NOT `IDictionary<string, object?>`, so it has its own dispatch arm in `TypeConverter`); see *JsonNode in TypeConverter* below.

**Other `Variables.Set` callers exist but don't mint user-named bindings:** `Action.RunAsync` rebinds `!data` per step; `list.add` falls back to `Variables.Set(ListName, list)` on the convert-non-list-to-list path; `cache/wrap.cs` restores cached `!data`. None of these are slots a user would `set %x% = ...` on, so the "sole" framing holds at the user-visible layer.

---

## String-not-iterable — `IsPlangIterable` / `IsPlangAssignable`

C# treats `string` as `IEnumerable<char>`. Plang treats strings as atomic. Two helpers in `app/data/this.cs` enforce this:

```csharp
internal static bool IsPlangIterable(object? value) =>
    value is IEnumerable && value is not string;

internal static bool IsPlangAssignable(Type target, Type source) {
    if (typeof(IEnumerable).IsAssignableFrom(target) && source == typeof(string))
        return false;
    return target.IsAssignableFrom(source);
}
```

Three call sites: `As<T>` variance fast path (so `Data<string>` doesn't variance-cast to `Data<IEnumerable>`), `Data.AsEnumerable()` (single-element wrap), and `Data.EnumerateItems()` (foreach). All route through these helpers so the rule has one source of truth.

**User-visible behaviour**: `foreach %s%` where `s = "hello"` runs the body **once**, with `%item% = "hello"` — not five times with each char. Pinned by `ForeachStringNotIterableTests` (C#) and the deferred `Modules/Loop/Foreach/StringNotIterable.test.goal2` (PLang). `As<IEnumerable>()` on a `Data<string>` falls into Rule 3 and produces a single-element list `["hello"]`.

---

## JsonNode / JsonArray dispatch in `TypeConverter`

`set ... type=json` mints a `Data<JsonNode>` (TypeMapping maps `"json"` → `typeof(JsonNode)`). Downstream typed handlers want concrete types (`LlmMessage`, `List<LlmMessage>`, etc.) so the converter must roundtrip. Caveat: `JsonObject` implements `IDictionary<string, JsonNode?>` (NOT `IDictionary<string, object?>`) and `JsonArray` implements `IList<JsonNode?>` (NOT non-generic `IList`) — neither matches the existing `IDictionary<string, object?>` / `IList` arms in `app/Utils/TypeConverter.cs`'s complex-source dispatch.

Fix lives at `TypeConverter.cs` (~line 336): `JsonNode` joins `IDictionary<string, object?>`, `JsonElement`, `IList` in the complex-source check (so the JSON-roundtrip serialize→deserialize-to-target arm picks it up); `JsonArray` gets its own element-iteration arm parallel to `JsonElement`-array. Pinned by `TypeMappingDictConversionTests`.

**Why this matters cross-cuttingly**: the LLM builder pipeline does `set %messages% = [...], type=json` then passes `%messages%` to a typed handler expecting `List<LlmMessage>`. Without the JsonNode/JsonArray arms, `JsonObject` slipped past every dispatch arm and landed at `TypeMismatch`, which surfaced as an NRE further down in `OpenAi.Query`. Anyone touching the type-conversion dispatch should keep these four arms (`IDictionary`, `JsonElement`, `JsonNode`, `IList`) symmetric — adding a new complex source means adding a parallel arm.

---

## `Data.Signature` never fills itself

`data.Signature` is the signature the Data holds: the one it arrived in, or the one `sign` gave it. Reading the property signs nothing, and it is null for a Data born here. A change to the Data drops it. An unsigned Data is signed only at the moment it is sent as `application/plang`, on a copy (`callbacks.md`, "Sign-if-missing — the plang format does it").

---

## `RestoredFrame` is a surrogate, not a `Call.@this`

`PLang/app/callstack/RestoredFrame.cs` is the position record callbacks use to identify their resume point. It carries the resolved live `Action` (linked to its Step → Goal in the live `app.goals` registry) plus the positional triple `(StepIndex, ActionIndex, Id)` captured at issue time.

**It is not a `Call.@this`.** It cannot be Pushed into `CallStack`'s AsyncLocal `Current`. It has no Stopwatch, no `OnSet`, no lifecycle. Restoring into a real `Call.@this` would tear up its invariants because Call's ctor is internal and lifecycle-coupled.

The dispatch path is: callbacks read `RestoredFrame` to identify the resume `Position`; `callback.Run` dispatches the bottom frame's Action through `App.Run`, which Pushes a *fresh* live `Call`. The surrogate exists so the snapshot wire shape stays a pure data record — restoring does not mean reconstructing the AsyncLocal frame in place.

---

## `Errors.Push` sets `error.App = this.App` for callback materialisation

`Error.Callback` is a property that materialises an `ErrorCallback` on demand by calling `app.Snapshot()`. For that call to land, the `Error` instance needs a path to the live App tree at the point the callback is asked for — which is later than the point the error was raised.

`PLang/app/errors/this.cs` solves this by setting `error.App = this.App` inside `Push`. Errors plumb through code that doesn't know about App; the back-ref means recovery callbacks can materialise without re-threading App through the throw site. If you reorganise error handling, preserve this assignment — `Error.Callback` reads `App` via this property and silently returning `null` would mask the recovery path.

---

## Action `Run()` returns are typed — and the `Data<T>` implicit-operator footgun

Action handlers declare their return shape on the method signature, not via a separate attribute:

- `Task<Data<T>>` for a concrete T (`Data<string>`, `Data<bool>`, `Data<byte[]>`, `Data<path>`, `Data<List<path>>`, …). Renders in the action catalog as `→ returns T`.
- `Task<Data<object>>` for genuinely polymorphic actions (`goal.call`, `llm.query`, `callback.start`, `loop.foreach`, the `list.*` cascade, `math.*`, `condition.*` operators returning bool/string/…). Renders as `→ returns data`.
- Bare `Task<Data>` for actions that produce no value (`output.write`, `error.throw`, side-effect-only writes). The catalog omits the `→ returns` line and the compile LLM rule treats `write to %x%` after such a step as invalid.

`Modules.Describe()` reads the signature by reflection; `action.@this.ReturnTypeName` carries T's PLang name; the per-step template (`stepActionDetails.template`) renders the return line; the compile LLM uses T as the type-annotation on the trailing `variable.set`'s `Value`. There is no separate `Type=` parameter — the `Data<T>` wrapper carries it.

**The footgun.** `data.@this<T>` defines an implicit operator `@this<T>(T value)` (`PLang/app/data/this.cs`). When `T = object` and the source value is itself a `Data` subtype, the operator silently wraps it — you get `Data<object>{ Value = Data<bool>{ Value = true } }` instead of the inner `Data<bool>` passing through. Bites every method declared `Task<Data<object>>` whose body returns a base `Data` or `Data<U>` it received from another call. Symptom: downstream `Value.As<bool>()` sees a `Data<bool>` where it expected a `bool` and either resolves to `default(bool)` or throws.

Mitigations:

- **For polymorphic forwarding actions** (the body genuinely returns a `Data` produced elsewhere — `goal.call`, `llm.query`, `condition.if` evaluators), stay on bare `Task<Data>`.
- **For owned-construction actions** (the body produces the value), explicit factory: `data.@this<object>.Ok(value)`. Never `return innerDataInstance;` from a `Task<Data<object>>` method.

Migration status as of branch `path-polymorphism`: ~60% of handlers typed (73 `Task<data.@this<…>>` vs 48 bare `Task<data.@this>`). The remaining bare handlers are either the polymorphic-forwarding carve-out above or genuinely void; both are correct shapes, not pending work. Audit before flipping a bare signature.

## Lazy materialization — `_raw`, `Materialize`, `ForceMaterialize`

A raw-backed `Data` holds the source form (`_raw`) and **defers parsing until first touch of `.Value`**. The renderer registry was already symmetric — read fragmented across `type.Convert`, `FromWire`, `path.JsonConverter`, `ConvertValue`, and three separate parse moments. This is the consolidation: one reader registry ([type-system.md](type-system.md#reader-registry--apptypereaderthis-the-read-side-mirror)) plus a lazy backing on `Data`.

```csharp
private object? _raw;      // undecoded source form: string for text, byte[] for binary
private object? _value;    // materialized; null until first touch of a raw-backed Data
private type?   _type;     // carries Name + Kind — what the reader dispatches on

public virtual object? Value
{
    get
    {
        if (_valueFactory != null) { _value = _valueFactory(); _valueFactory = null; }
        if (_value == null && _raw != null)
            _value = Materialize();   // reader.Of(Type.Name, Type.Kind).Read(_raw, Kind, ctx)
        return _value;
    }
}
```

**Construct via `Data.FromRaw(raw, type, ctx, name)`** — the channel boundary uses this. An inline-authored value (`set %x% = 5`) sets `_value` and leaves `_raw` null; which field is set tells you the origin (no mode flag). The `%var%`-resolves-fresh-per-read contract is untouched on the authored path.

**`_raw` is `string | byte[]`, not always bytes.** A json file's raw is the json string; an image's raw is `byte[]`. No utf-8 encode tax on the common path.

**`_raw` survives materialization; mutation invalidates it.** `Materialize()` sets `_value` but does **not** clear `_raw` — that is the verbatim-passthrough invariant ([wire-serialization.md](wire-serialization.md#wire-passthrough--rawuntouched--emitrawverbatim)). The `Value` setter, `SetValueDirect`, and navigation-set all clear `_raw` so subsequent serialize renders from `_value` via the renderer.

**Two lazinesses, kept distinct.** `_valueFactory` / `DynamicData` is *recompute-on-every-access* (a live view); `_raw` materialization is *parse-once-and-cache*. Different meanings, both kept; the `Value` getter runs the factory first, then the raw materialize.

**Access-driven resolution.** `ScalarValue` (the `%x%` / `write out %x%` rule) returns the raw source form without a structured parse: a text raw is the string, a byte raw decodes utf-8 strict (else stays `byte[]` — never lossy mojibake). Navigation (`%x.field%`) and `as <type>` / `As<T>` go through `Materialize` or `ForceMaterialize`. Property access (`%x!prop%`) reads `Data.Properties` — body untouched, status checks don't materialize.

**`ForceMaterialize()` is the navigation seam.** A typed, still-textual `_value` is promoted to `_raw` and read through the registry; an already-raw-backed value just materializes. This is the replacement for the deleted `ConvertValue` path.

### Errors stay in Data, surface at touch-time

A `Read` that fails (malformed json, wrong shape) stamps an `Error` on the Data with `Key == "MaterializeFailed"` — touch-time, not a throw into the courier. The catch in `Materialize()` excludes `NullReferenceException` / `OutOfMemoryException` / `StackOverflowException` only; everything else (including `TargetInvocationException` unwrapped to its inner) becomes a `MaterializeFailed` Error naming the variable and the kind.

**Surfacing the error past navigation.** The bare `.Value` getter is best-effort (caches the error, returns `null`). Navigation seams that trigger materialization must then check `Error?.Key == "MaterializeFailed"` and return `FromError(Error)` — otherwise the navigator's own `NotFound` shadows the real parse error and the developer sees "not found" instead of "failed to read %cfg% as json". Three seams enforce this:

| Seam | File:line | What it does |
|---|---|---|
| post-`Value` access | `app/data/this.Navigation.cs:250` (`GetChildValue`) | after `data.Value` returns null, check `Error.Key == "MaterializeFailed"` → `FromError` |
| post-`ForceMaterialize` typed-string | `app/data/this.Navigation.cs:277` (`GetChildValue`) | typed-string branch — same check |
| uninitialized-parent guard | `app/variable/list/this.cs:275` (`SetValueOnObjectByPath`) | after `parent.ForceMaterialize()` — same check |
| `target == null` guard | `app/variable/list/this.cs:309` (`SetValueOnObjectByPath`) | set-path on raw-backed parent — same check |

Regression pinned in `PLang.Tests/App/LazyDeserialize/LazyDataTests/MaterialiseErrorPathTests.cs`: `Navigation_OnMalformedJson_SurfacesMaterializeFailed_NotNotFound` — `GetChild("host")` on malformed JSON returns `Error.Key == "MaterializeFailed"` naming the source, not `NotFound`. The companion tests pin the read-time→touch-time deferral and the OBP "data rides sealed" contract (couriers don't see throws).

**Behavior change to watch.** Parse errors move from read-time to touch-time. A malformed json file no longer errors at `file.read` — it errors at first navigation (`%cfg.host%`) or `As<T>`. The touch-time error names the source ("failed to read %cfg% as json"). Acceptable, but it relocates *where* a developer sees the failure.

### `Materialize` vs `ForceMaterialize` — discriminated by role

- `Materialize()` (private, read-through). Called only from the `Value` getter when `_value == null && _raw != null`. Catches and stamps the touch-time error.
- `ForceMaterialize()` (internal, force-in-place). The navigation seam — promotes a typed string `_value` to `_raw`, then triggers `Materialize` via `_ = Value`.

The earlier one-vowel pair (`Materialise` / `Materialize`) was a footgun; renamed to `ForceMaterialize` for the navigation seam. Method-name occurrences of "Materialise" that still appear in tests are spelling cosmetics, not callsites.

## Truthiness — `IBooleanResolvable` and async condition evaluation

A value's boolean meaning belongs to the value, not to `Data`: each item answers `IsTruthy()` (null, `""`, `0`, `false`, an empty list or dict are not truthy; whitespace is content, so `"  "` is), and `AsBooleanAsync(context)` (`app.data.IBooleanResolvable`, which every item implements; the default asks `IsTruthy`) when the answer needs I/O. **Do not** add type-specific cases to `Data`.

**Empty is not the same question**: `isempty` asks whether there is nothing in the value, `isnotempty` its negation. `Data.IsEmpty()` reads what the Data holds as `ToBooleanAsync()` does, then asks the item (`item.IsEmpty(context)`): null, `""`, `[]`, `{}`, a table with no rows, code with no characters, binary or an image with no bytes, a directory with nothing in it and a file of 0 bytes are empty; `0`, `false` and `"  "` are not. A type that can hold nothing says so itself; every other is never empty. `is null` is taught to the builder as `is empty`.

**Equal is the value's own answer too.** `item.Compare(other, context)` lets the higher `Rank` drive, and the driver's `Order` reads the other side through its own `Create` (`"5"` equals 5, a text beside a path is read as a path). A type with an `Equals` of its own has `Order` and `Equals` ask one private place, so a step and .NET agree, and its hash agrees with its `Equals` (`number` keeps two: a step compares to a set number of digits, .NET exactly). `item`'s own `Order` says equal for the same object or when `Equals` says so. `list` and `dict` may wait for a row, so only `Order` answers for them; an image has an `Order` by its bytes and no `Equals`.

**Is it there** is the value's answer too: `item.Exists(context)`, asked by `variable.exists` on the value as it stands. A value held is there. `path`, `file`, `url` and `directory` ask their place and read nothing, and answer a refusal as it is (`AsBooleanAsync` answers a no there). An image asks its path while its bytes aren't read, a value nobody has read answers as what it reads into (kept nowhere), and json content is there without a parse. Whether the *variable* is set is `variable.defined`.

A value that doesn't exist is empty and not truthy: an absent Data (`IsInitialized == false`) holds the null item, which answers for it, so no caller checks `IsInitialized`. Presence — "was it given" — is a different question, `Data.HasValue` (`""`, `0` and `false` are present): the generator's typed slots, an http `Body`, crypto hash/verify ask that.

`Data.ToBooleanAsync()` is THE door (`PLang/app/data/this.cs`, see `this.code.md`): it reads what the Data holds (`Held()` — a reference followed; one that names nothing, a variable never set or a property its value hasn't, is a failed read, `VariableNotFound`; a field a schema has that wasn't sent is the null item, with no error; any other value opened through its door, so a `[]` literal parses), then asks the item. A failure on the way (a parse, a read) lands on the Data, and a condition answers that error, never "empty". `Data.ToBoolean()` is the sync face (`Peek().IsTruthy()`, no read).

`path` overrides `AsBooleanAsync` — truthiness means "does the resource exist". For `FilePath` that's a stat; for `HttpPath` it's a HEAD request. Because the probe can be I/O, the entire condition-evaluation pipeline is **async**:

- `IEvaluator.Evaluate(operator, left, right, context)` returns `Task<data.@this<bool>>` (`PLang/app/module/condition/code/IEvaluator.cs`); no operator is Left's own truth. `if`, `elseif`, `compare` and `assert.compare` all ask it, so a replaced evaluator changes all four.
- `Operator.Evaluate` is `Func<data.@this?, data.@this?, context, Task<Answer>>` (`PLang/app/data/Operator.cs`); `Operator.Truth` is a value's own truth as a plang bool.
- `assert.compare` asks the same operators an `if` does (`PLang/app/module/assert/code/Default.cs`).

A new operator or evaluator must `await`. A new type that wants scheme-defined truthiness overrides `AsBooleanAsync` — never edit `Data.ToBooleanAsync()` to special-case it.

## Recursion guards belong on the value, not on a parallel context layer

When a type's instance can re-enter itself through its own body (a goal
channel whose body writes to channels, a step orchestrator that may
evaluate sub-steps, an event binding that fires on a hook the binding
itself triggers), the question is *where the "I'm already running" bit
lives*. Two shapes appear:

1. **Push a parallel view onto the owning context, resolve against it.**
   Snapshot the registry at boot, override it during the call, swap it
   back. The lookup site asks "which view am I in?" and walks the
   resulting collection.
2. **Put the bit on the instance itself, branch at the lookup site.**
   One `AsyncLocal<bool> _executing` (private) on the instance, one
   public `IsExecuting` getter, one `if … return null` at the registry
   lookup. The registry stays single-view; the instance carries its
   own discipline.

Default to **#2**. It is the OBP-aligned shape: the type that owns the
data owns the rule that guards it.

`channels` on `builder-ergonomics` migrated from #1 to #2:
- **What was deleted** — `Actor.FoundationalChannels`,
  `FreezeFoundational`, `PushChannelsOverride`,
  `AsyncLocal<AppChannels?> _channelsOverride`, `AppChannels.Snapshot`,
  the foundational-lazy-init in the actor.
- **What replaced it** — `Channel.Goal.@this._executing` +
  `IsExecuting` (private field, public getter), one branch in
  `AppChannels.Get`:
  `if (channel is channel.goal.@this g && g.IsExecuting) return null;`

The shipped bug that forced the migration is the canonical failure mode
of shape #1: a foundational snapshot taken on first access froze the
registry to whatever was registered at that moment, making everything
registered later invisible to writes from inside a goal-channel body.
The "boot-snapshot" approach also conflated "guard against
self-recursion" with "see only the boot view of the world", which are
unrelated concerns. The repro is `.bot/builder-ergonomics/foundational-channels-snapshot-bug.md`.

### Tells that you're drifting back into shape #1

- "The lookup needs to know which view it's in" → add a flag on the
  resolved object, branch at the lookup instead.
- "I need an AsyncLocal stack of registries / channels / contexts to
  swap during the call" → if the *only* reason the stack exists is to
  hide the calling instance, an AsyncLocal `bool` on the instance is
  enough.
- "The snapshot is lazy on first access" → a lazy snapshot ties the
  view to whatever wall-clock event happened to fire first. Future
  registrations are silently invisible.

### When shape #1 IS the right answer

If the override needs to expose a **different set of values** (different
channels, different bindings) — not just hide the calling instance —
then a real overlay layer earns its keep. The smell-test: can you
describe the override as "everything stays the same except instance X
acts as if it weren't here"? If yes, shape #2. If you actually need to
substitute X with a different X (mocking, scoped-fixture tests, a real
permission override), shape #1.

Cycle A→B→A under shape #2: A is executing (its `_executing` is true),
A's body writes to B (B is free), B is executing (its `_executing` is
true), B's body writes to A — A is now executing on the same async
context, lookup returns null, `ChannelNotFound` surfaces. The bit flows
down the await chain; no central registry view to swap.
