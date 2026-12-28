# Type System Notes

> Part of the App architecture notes — index in [`good_to_know.md`](good_to_know.md).

## A kind is a type (kind-is-type, 2026-10)

The `kind-is-type` branch (plan `test/plan/kind-is-type/start.md`; decisions 743–850 in `.bot/kind-is-type/architect/summary.md`) settled what a kind is. It supersedes the older framing in the sections below, where a kind reads as a loose `.pr` refinement or a codec beside the type. The model now:

**A kind IS a type, under its parent.** `kind.@this : app.type.@this` (`PLang/app/type/kind/this.cs:20`), and `kind<T> : kind : type` (`PLang/app/type/kind/this.Generic.cs:16`, `where T : app.type.item.@this`) names the parent the kind sits under — `decimal` is a `kind<number>`, `json` a `kind<item>`, `md`/`xml` kinds of `text`, `csv` a `kind<table>`, `png`/`jpg` kinds of `image`, `iso`/`short`/`dotnet` kinds of `duration`, `file`/`http` kinds of `path`. A kind registers under its parent, never at the top, so "what is a kind?" has an answer: `%!app.type["number"].kind.list%`.

**A kind is its parent except where it says otherwise.** `kind<T>` is the one seam where a type question a kind does not answer itself passes up to `T` — a concrete kind overrides only what is its own (how its value parses, the token it reads and writes, its MIME); every other fact resolves to the parent, written once in `kind<T>`, and the parent never asks its kind back. The kind's `Family` is the parent's registry entry (`this.Generic.cs:18–22`), so a decimal's description/examples fall back to number's. A value's own operations (`add`, `round`, `split`) stay on the value class: a decimal is a number value, an md file a text value.

**Names on two levels, like files in folders.** A top-level type's name is unique app-wide (its `[PlangType]` word, else its namespace); two classes claiming one name are refused at load. A kind's name is unique only *under its parent*, and a kind is found only through its parent (`%!app.type["number"].kind["decimal"]%`) — there is no app-wide search for a kind by name (that lookup, `Kind(string)` and `type/list`'s name branch, is gone; decisions 828/774). MIME and extension lookups (`.md`, `application/json`) stay app-wide, each owned by one kind.

**The written form stays `{name, kind}`, and it nests.** `{number, kind: decimal}`, `{item, kind: json}`, `{list, kind: path}`, `{list, kind: {list, kind: path}}`. `%n!type.name%` is `number`, `%n!type.kind.name%` is `decimal`. A kinded type's face is `name<kind>` — `kind.IsEmpty ? Name : $"{Name}<{kind.Name}>"` (`PLang/app/type/this.cs:571`; F4.2, decision 834; replaces the hardcoded list/dict/choice switch).

**`[Kinds]` is not gone.** It stays on parents whose kinds are *value subclasses* — `input`, `screen`, `browser`, `query`, and `text` (for `separator`) — each kind object a typed `kind.subclass<T>` (`PLang/app/type/kind/subclass/this.cs`). What went is `[Kinds]` as the way a *codec* family found its parent; codec and format kinds name their parent through `kind<T>` (decisions 782/788).

**Named values aren't kinds.** A type carries its own list of named values — closed (`choice`'s sets, `bool`'s true/false) or open. `separator` is text's kind (`PLang/app/type/item/separator/this.cs`, `{text, kind: separator}`, decisions 783/788): a `text` subclass holding its own OPEN set (`line`, `comma`, `tab`, `space`, `semicolon`; any characters allowed), so `%line% is text` is true.

**A format owns its bytes until first use.** A format holds its raw bytes and answers its own parse; it stays bytes until read into, and passing it on writes the bytes unread. `{item, kind: json}` carries its bytes unread and parses on first use, through `data.Open()` (`PLang/app/data/this.cs:322`), into a plang value — an object into a `dict`, an array into a `list`, a scalar into its native (`PLang/app/type/item/kind/json/this.cs:73–80`). There is no `JsonElement` carrier and no navigator; the parsed value narrows with the json source riding as history, so after the read `%cfg% is dict` is true and `%cfg.db%` reads a plang value (decisions 805/826/828). The parse is kept per context for as long as something holds it, and no longer (`kind/json/source.cs`): the parsed value holds the content it came from in its history, so a content that held its parse would keep both for as long as the context lives. Once the parse is collected, the next ask parses again.

**json is written as its layout setting says.** `%!app.type.kind.json.setting.layout%` (`--type.kind.json.setting.layout=compact`) is `formatted` (the default: indented, every line ended by LF on every OS) or `compact` (one line); the value is read once where json's `Encode` starts (`PLang/app/type/item/kind/json/this.cs:45`, the setting at `kind/json/setting/this.cs`). json writes every character as itself, with no `<`, `>` or `&` escape: json is no page, and the `| json` filter of a page template escapes those three itself (`docs/modules/ui.md`). plang's own wire (`application/plang`), a digest and a `.pr` have writers of their own and never read the setting.

**jsonl is a kind of item: one json value per line** (`PLang/app/type/item/kind/jsonl/this.cs`; `.jsonl` and `.ndjson`, `application/jsonl` and `application/x-ndjson`). Read, it is the list of its lines, each read by json's own `Parse`; a CR before the LF is part of the line's end, a blank line is skipped, and a line that is no json is refused as `MaterializeFailed` naming its line number. Written, it is a record per line, compact, ended by LF, every character as itself: a list writes one line per element and any other value (a dict included) is one record. A list writing differently here is the established pattern, a virtual on `item` that `list` overrides (`item.Write(jsonl.Writer)`, `type/item/this.cs:918`, `type/item/list/this.cs:322`), as for the text and formal writers. A line is a whole record, so a writer asked for a bare token (a Debug view's dump) refuses with `JsonSerializeError` and writes no line. A file saved as `.jsonl` and read back is the same list.

**A kind says how its files are added to** (`kind.Append(value, file)`, `PLang/app/type/kind/this.cs`). It answers what the file ends with and from where, and the disk writes it (`filesystem.Append(place, end, from)`); `append` never asks which format the file is. By default the value goes in at the end and the file isn't opened. json's answer keeps the file one list: a list gets the value before its `]`, only its end being read, so adding to a big file costs what adding to a small one does; a list added gives its rows; a file of one value is read whole and written as a list with that value first; a file with nothing in it gets a list. What is added (prefix, value and postfix) must be one json value, so a line break passes and a dash does not. A value json can't add, a single value that is no json, or a list that doesn't end as one, is `JsonNotAppended`, the cause of the step's `NotAppended`, and nothing is written. A list is judged by how it begins and ends: what stands between is not read.

**csv is a format; what it reads to is a `table`, with no kind** (`PLang/app/type/table/`), as an opened json is a `dict`. In plang's own format a table writes `{"headers": […], "rows": […]}`, each row keyed by its header, so a table with no rows keeps its columns (`table`'s override of `Write(plang.Writer)`, read by `table/serializer/Plang.cs`). json, text and output write the rows alone.

**A kind is walkable from a goal.** `%!app.type.kind.json%` is the json kind, and a kind's settings are the ones its own class names, never its type's: `%!app.type.kind.json.setting.layout%` keeps `kind` in its path because an address follows the class's folder (`type/item/kind/json` is `app.type.kind.json`). A goal reads a kind's facts (mime, extension, compressible, text-ness, name) but cannot rewrite them: the kind is every app's (`PLang.Tests/Types/App/Types/KindWalkWriteProbeTests.cs`).

**Settings are their own top-level types, not kinds.** Each settings class is its own type named by namespace (`app.module.llm.setting`), a nested one through its owner (`app.module.llm.decider.setting`); the address a program writes stays `%!llm.decider.setting%`. A saved row is written as its own type and read back by it — the item makes itself from its stored record (decisions 789/796). **No reader is kept for an old stored shape** (decision 790, pre-1.0, no backward compat): an old `{setting, kind: <path>}` row is not read; a store holding one is fixed by hand once, and the unreadable row is loud — it names its key and says to delete it and set it again (decision 799). A row whose type the app doesn't hold (its module is gone, another plang wrote it), or a choice of a set that is gone, declines the same way (`UnknownType`, `type/reader/Record.cs`): the app starts, and only a read of that setting fails, with why.

**The three locked-core additions this branch made** (each with Ingi's approving decision, re-pinned under the surface golden):
- **`OwnInternal`** (831) — one more `Own*` hook so a kind answers its own `Internal` through its class, else its parent's: `Internal { get => OwnInternal ?? kind.OwnInternal ?? Family._internal; }` (`PLang/app/type/this.cs:736`, hook at `:652`). Host kinds `{item, dict/list/*}` are Internal; `{item, json}` is offered to the builder.
- **`file.read`'s `Type` slot** (832) — `data.@this<app.type.@this>? Type` (`PLang/app/module/file/read.cs:21`), mirroring `variable.set`'s. None given: the extension decides the reference type. Given: the bytes are read now and the declared type births itself from them, landing as that type (so `read 'notes.md' as text` lands a `text`, not a `{file, md}` reference).
- **The `name<kind>` face** (834) — above, `type/this.cs:571`.

## `IExitsGoal.ShouldExit()` — Value-side opt-out for resolved sentinels

`IExitsGoal` is the marker the engine queries via `result.ShouldExit()` to decide "stop here, capture a Snapshot, return through the channel". `ShouldExit()` is **virtual with default `true`** — the marker alone is enough for a type that always means "suspend".

A value that could be either state would override it — but no type rides both: a pending state and its
resolution are two values. `Ask` is only the pending state:

```csharp
public sealed class Ask : IExitsGoal { }   // pending — ShouldExit() is the default true
```

`output.ask` returns the answer as it comes. On the suspend path a message channel answers a pending `Ask` with the
Snapshot on its Data → `ShouldExit()` is true, the step loop short-circuits. Answered — a stream's line, or the
resume path's pre-bound answer — the result is the user's data itself (a line typed is text), so `write to %name%`
binds "Ada" and `%name% equals "Ada"` compares it directly.

The carve-out: `Data` with only `Type` set (no Value) still triggers the **Type-side** exit check. The Value-side `ShouldExit()` only fires when a Value is present.

Pattern to copy when adding another resolved-sentinel type: implement `IExitsGoal`, expose a nullable "answer-like" field, override `ShouldExit()` to return false when that field is bound. Don't reach for a separate "ResolvedAsk" subclass — one record, two states, the override carries the semantics.

## Typed values — `app/type/<name>/`, per-(type, format) renderers, `type` + `kind` as separate fields

> **Superseded in part by kind-is-type (2026-10)** — see [A kind is a type](#a-kind-is-a-type-kind-is-type-2026-10) above. A kind is now a type under its parent (`kind<T> : kind : type`), found only through its parent; the per-format renderer *table/registry* framing still describes the serializer layer, but a kind is no longer a loose `.pr` refinement. The written form `{name, kind}` and "int/decimal are kinds of number" still hold.

Higher-level PLang values (`number`, `image`, `code`, `path`, `datetime`, `duration`, …) live as folders under `PLang/app/type/<name>/`. Each owns a small contract: `this.cs` (the value + `[PlangType]` + `IBooleanResolvable` truthiness), `this.Parse.cs` (`static Resolve(value, context)` — runtime construction), `this.Build.cs` (`static Build(value) → kind` — build-time kind derivation), and a `serializer/` subfolder.

**`type` + `kind` are separate `.pr` fields.** Every value carries a high-level `type` (the routing key) and an optional `kind` refinement, stored separately — never as a `type:kind` string. The `kind` is stamped at build by the type's own `Build(value)` method, the build-time sibling of `Resolve`. So **`int`/`decimal`/`double` are kinds of `number`**, `jpg`/`png` are kinds of `image`, `csharp`/`python` are kinds of `code`, `http`/`file` are kinds of `path`. Number isn't special; the LLM is shown a type's kinds only when developer-meaningful (number's precision) — otherwise `Build()` derives the kind silently.

**Per-(type, format) serializer dispatch.** Each type owns `serializer/<format>.cs` files — one `Default.cs` (uniform rendering) plus a file per format that genuinely differs. `image/serializer/text.cs` renders a path placeholder, `image/serializer/protobuf.cs` raw bytes, `image/serializer/Default.cs` base64. The filename **is** the format selector, the folder name **is** the type. The source generator emits a `(typeName, formatToken) → Write` table; the writer carries its `Format` token and looks up. No `IWireWritable` interface on the value; no mime switch inside any method.

**Two `Build`s, kept distinct.** The **action** `IClass.Build()` decides an *action's* return type when it's dynamic (e.g., `file.read.Build()` reads the extension and resolves it to `image`). The **type** `Build(value)` decides a *value's* `kind`. They cooperate: `read photo.jpg` → action's Build sets `type = "image"`, type's Build sets `kind = "jpg"`.

**Multi-faceted values compose, not union.** A file-backed `image` carries a `Path` property of type `path` (nullable when constructed from raw bytes). `%photo.Path.Exists%` navigates through the typed-property catalog. No `path|image` union — the routing key stays single.

**Runtime DLL loading extends the catalog.** `code.load` scans the loaded assembly for `[PlangType]` classes and `ITypeRenderer` implementations as well as `ICode`. Runtime registrations outrank generator-emitted ones at resolution + rendering, but cannot rewrite what the source generator already baked into compiled handler slots and shipped `.pr` stamps. Five names are **sealed** against shadowing (`identity`, `signature`, `signedoperation`, `callback`, `channel`) because their bodies are signing- or transport-load-bearing — attempting to register one fails with `TypeLoadCollision`. `Loader.SealedNames` enforces this at every register site.

**Couriers never read `.Value`.** Variable memory, callstack, channel routing, signing, the wire envelope all key on `Data.Type` (and `Data.Kind` when relevant). Only **leaf actions** (handlers declaring `Data<T>` parameters) and **leaf serializers** (the per-(type, format) renderer files) get to dereference `Data.Value`. This is the OBP ["data rides sealed" rule](object_pattern_formal.md) — the *broken seal* smell in `/CLAUDE.md`'s OBP list.

Full design (movie, build-vs-runtime trace, dispatch mechanism): the architect plan on the `plang-types` branch — `.bot/plang-types/architect/plan.md` and the seven stage files alongside.

## Strict kind — `as image/gif strict` validates wherever the bytes appear

> **In transition under kind-is-type (2026-10).** Strict's probe moves onto the format kind (a format owns its own bytes and their check; decision 786). The `kind/strict ×4` suite named in the plan's *Why* is **carried, still red at merge** — the same reds exist on `runtime2`, so it is not a regression, but the fix did not land on this branch (auditor finding F-SC-1). Treat the interface shapes below as the prior model; re-verify against source before relying on them.

`as <type>/<kind> strict` says "the value must really be a `<kind>`, not just declared as one". A PNG written to disk as `photo.gif` and bound with `as image/gif strict` must fail — but the failure can happen at three genuinely different moments depending on when the bytes are available. Two interfaces on `app.data` carry the discipline, and `image.@this` is the sole implementor today (audio/video planned).

```csharp
public interface IKindValidatable                              // stateless sniffer
{
    (bool ok, string? actualKind) ValidateKind(object value, string requiredKind);
}

public interface IStrictKindEnforcer                           // imprint that rides with the value
{
    void RequireStrictKind(string kind);
    (bool ok, string? actualKind)? CheckStrictKind();          // null = not loaded yet → defer
}

public sealed class StrictKindMismatchException : Exception { ... }
```

**Two interfaces because validation and enforcement are different jobs.** `IKindValidatable` is a pure sniffer — "do these bytes match this kind?" — usable without state. `IStrictKindEnforcer` is the imprint that travels with a path-backed value so its own load seam (`image.BytesAsync`) can throw on mismatch the `set` never saw. The markers live next to `Data` (the dispatcher), not on the concrete value type, so strict's machinery depends only on the marker, not on `image` specifically.

**Why both `text.@this` and `image.@this` don't implement these the same way.** `text` doesn't implement `IKindValidatable` — there is no probe that distinguishes plain text from markdown by content, so `as text/md strict` degrades to "kind name accepted". `image` implements both: magic-byte sniffing answers "are these bytes really a GIF?", and the imprint defers the check to load time.

**Three enforcement gates in `variable.set` — not redundant, each catches a case the others can't.** The chain at `variable/set.cs:131-274` is annotated in-source with exactly this rationale:

1. **Build time** — `ValidateBuild` rejects a literal value when its spelling can be checked at compile (`set %img% = "real.png" as image/gif strict` with a literal path the builder reads).
2. **Run time, `IKindValidatable` probe** — `set.cs:181-195`. A `%var%` value resolved at run time is fed through `TryInstantiateValidator` (constructs a probe from raw `byte[]` when the type's primary ctor accepts them) and rejected before the binding mints.
3. **Materialization time, `IStrictKindEnforcer` imprint** — `set.cs:264-274`. The `RequireStrictKind` imprint rides with the value; for a path-backed image where bytes aren't in memory yet, `CheckStrictKind()` returns `null` (defer) and the read that loads the bytes is refused. Bytes that break the kind are not kept, so each later read is refused too.

**Strict×lazy at the chokepoint — handled by `Data.Load()`.** A path-backed strict image never throws at `set` (the bytes aren't loaded yet); without intervention, every consumer reads sync `image.Bytes` → `Array.Empty<byte>()` and strict never fires. The fix is an async pre-pass run at the serialize chokepoint — see [`Data.Load()` in wire-serialization](wire-serialization.md#dataload--async-pre-materialization-at-the-serialize-chokepoint).

**Receiver-side discipline.** The `Strict=true` flag stamped on the wire does **not** auto-impose strict on the receiver without an explicit `as ... strict` clause. Signing is the trust boundary; strict is a developer ergonomic for the side that owns the binding. (Security audit: `.bot/type-kind-strict/security/v1/result.md` F2.)

**Forward-looking discipline for future implementors.** Any new `IKindValidatable` ctor is auto-invoked on user data by `TryInstantiateValidator` — **public ctors of `IKindValidatable` types must be side-effect-free**. Anything that opens a connection, writes a file, or otherwise touches the world from a constructor breaks the strict-probe contract.

## Reader registry — `app.type.reader.@this`, the read-side mirror

A value writes itself to an `IWriter`; its type's reader builds it from an `IReader` (both in `app/type/format/`). The format decodes bytes into tokens and the type builds its value from them, so one reader serves every format.

**The shape.** A type ships its read as `app/type/item/<name>/serializer/Reader.cs`, implementing `ITypeReader` (`Read<TReader>(ref TReader reader, string? kind)`); it is found by namespace convention. The reader carries what a read needs (`View`, `Context`, `Source`), so `Read` takes no bag of its own. A type with no reader of its own reads its stored record and asks its item to make itself (`ICreate.Create`), which is how settings read back.

**Errors stay in `Data`, never throw at the courier.** A read that fails (malformed json, wrong shape) produces a `Data.Error` rather than throwing. See [navigation seams](data-internals.md).

## `app.X` is the collection node — `[name]` / `.list` / `.current`

Across the `singular-namespaces` refactor every plural `App<Plural>`
wrapper alias (`AppGoals`, `AppChannels`, `AppEvents`, `AppModules`) was
deleted. The replacement is the **collection-node convention**: every
concept `X` in the PLang vocabulary exposes its collection at `app.X`
(type `app.X.list.@this`, folder `X/list/this.cs`), owned once by the
singleton `app` (or by `actor` for `channel`). Selection, enumeration,
and "what we're currently inside" are all on the node:

```csharp
app.Goal["main"]            // select one by name/key — throws on miss
app.Goal.list               // enumerate (IEnumerable<goal.@this>)
app.Goal.current            // the goal execution is currently inside
                            // (reads CallStack.Current.Action.Step.Goal)
```

**`.current` exists only where execution flows through.** A concept that
nothing is ever *inside* — `type`, `channel`, `event`, `module`, `format`
— has **no** `.current`. Reach for the registry on the node, not for a
fictional current.

**Registry = selection + lifecycle; behavior lives on the element.** A
type-switch (`is X.subtype` or `switch (registry[name])`) inside a
registry method is misplaced behavior — push it onto the element as a
virtual member. The collection never lives on the element, and the
collection is never a flat property on `app` either (the deleted
`App<Plural>` aliases were exactly that smell).

**`module` is a no-`.current` service.** Action modules are dispatched,
not navigated. `app/module/this.cs` (= `app.module.@this`, the type) is
the action registry; the property surface is `app.Module` (PascalCase).
`app.Module.Describe()` walks the registered handlers for the catalog;
`app.Module.Schema.Build()` produces the LLM action catalog snapshot.

The full token map for the rename (plural → singular) lives in
`app-tree.md`; the canonical OBP smell (*naked collection* — public mutable
collection with rules enforced from outside) is what was being fixed.

## Producer-stamping invariant — `Data.Type` propagation

`Data.Context` is **non-null end-to-end** post-`singular-namespaces`.
But `Data`'s constructor sets the internal `_type` field directly
(bypassing the setter), which means `type.@this.Context` is **not**
populated at construction. It is propagated **only** by the
`Data.Context` setter — when a downstream owner stamps the Data with a
context, the setter also writes through to `_type.Context`.

The invariant:

> A `type.@this` entity that fronts a `Data` is stamped *by the Data*,
> not at its own construction. Code that reads `type.Fields` /
> `type.Values` / `type.Example` (the catalog-fold properties) **before**
> the carrying Data has been stamped will throw
> `InvalidOperationException` via `type.Promote()`.

Two carve-outs from the throw:

- **Primitive entities** — constructed via the 2-arg ctor that flips
  `_foldLoaded = true`. `app.Type["string"].Example` is reachable
  without any App or stamped Data.
- **`ClrType` reads** — the chain
  `_clrType ?? Context?.App.Type.Resolve(name)?.ClrType ?? GetPrimitiveOrMime(name)`
  falls off to `null` instead of throwing. Tests pin both branches:

```csharp
TypeFoldRead_OnUnstampedDomainEntity_ThrowsHard       // Promote() fires
TypeFoldRead_OnPrimitiveEntity_DoesNotThrow_EvenWithoutContext  // _foldLoaded=true
ClrType_OnUnstampedDomainType_ReturnsNull             // silent null, no Promote
```

(All three in `PLang.Tests/App/SingularNamespaces/NullabilityTests/NonNullInvariantTests.cs`.)

**Why this matters for module authors.** A new module that constructs a
`type.@this` itself (instead of `app.Type["name"]`) and reads fold
properties on it before stamping the Data will hit the throw. The fix
is always to either (a) route through `app.Type[...]` to get a stamped
primitive entity, or (b) stamp the carrying Data with a context before
reading. Don't add `?.` to the fold-property accessors — the throw is
the contract; the dot-chain is defense-in-depth on top.

## `type.@this.Null` — non-null sentinel on `Data.Type`

`Data.Type` is non-null end-to-end. A `Data` with no declared type
returns the singleton `type.@this.Null` (`IsNull = true`,
`ClrType = typeof(object)`) instead of literal null. Three concrete
consequences:

- **Call sites don't null-check `Data.Type`.** Copying
  `dest.Type = source.Type` is unconditional — the setter recognises
  `Null` by `ReferenceEquals(this, Null)` and clears `_type` so the
  sentinel doesn't propagate as a real assignment.
- **Wire skips emission.** `Wire.Write` does not emit a `"type"` field
  for `Data` whose type is `Null` — the on-wire shape matches the
  pre-rename "no type stamped" case, so callbacks signed under the old
  shape still verify.
- **Don't construct `new type.@this("null")` to mean Null.** That gives
  you a real entity named "null", not the sentinel. The codeanalyzer v4
  F1 note (auditor v1 F2) tracks the latent footgun where
  `IsNull => Value == "null"` is string-magic instead of
  `ReferenceEquals`; a future coder pass will tighten this. Today, the
  only correct way to get the sentinel is `type.@this.Null`.

## A type's schema

A type carries `{Name, Kind, Strict, Template, Schema}`. A schema says which fields a value has and what each may hold, beside the kind: `{name: dict, schema: createUser}` is a dict. A dict can be of one type as a list can (`dict<number>`). `app/type/schema/` holds a schema, its reader and the app's list of them; `app/type/rule/` is what every rule is, with each rule under the type it is about (`type/item/<type>/rule/`). Whether a value is a `<word>` is the value's to answer (`item.Is(name, context)`). For the step writer: [schema](schema.md).

## `dict.@this` and `list.@this` — native PLang collection types

`dict.@this` (`PLang/app/type/dict/this.cs`) and `list.@this`
(`PLang/app/type/list/this.cs`) are the native PLang value types for
objects and arrays. They are symmetric peers:

- **`dict`** — an ordered key→Data map (`_entries` list + `_index`
  dictionary for O(1) case-insensitive lookup). Implements
  `IBooleanResolvable` (empty = falsy) and `IEquatableValue` (structural,
  order-insensitive). Does **not** implement `IOrderableValue` — dict is
  equality-only; `Compare.Order` throws for it.
- **`list`** — an indexed sequence of Data rows. Implements
  `IBooleanResolvable`, `IEquatableValue` (element-by-element), and
  `IOrderableValue` (lexicographic). Also implements `IListLeaf` (see
  below).

**Collections hold Data end-to-end.** An element stored inside a dict or
list keeps its own type-tag and signature; nothing is decomposed to a raw
CLR scalar on entry. Nested access (`%obj.key%`, `%list[0]%`) retrieves
the full Data, so type and signing round-trip through nested structures.

**`[JsonConverter]` governs the raw STJ view only.** The `application/json`
channel, snapshot-clone round-trips, and debug display use the converter;
the `application/plang` wire never does — there, values ride through
`Data.Normalize` → the json.Writer's dict/list arm. The converter is not
a violation of "domain types ride the wire as property bags" — it is the
raw-json view only, not the wire path. Without it, STJ would reflect the
C# `_entries`/`_items` surface instead of the PLang key/element layout.

**`dict.ToRaw()` / `list.ToRaw()`** unwrap to `Dictionary<string, object?>`
and `List<object?>` at the typed-conversion boundary (record construction,
`set ... type=json`, wire-shape reconstruction). The in-memory graph stays
Data-keyed; `ToRaw()` is the read-out form only, not a mutation path.

## `Compare` — single typed-compare mediator

`app.data.Compare` (`PLang/app/data/Compare.cs`) is the one place where
two values are ordered or tested for equality. Both the condition operators
(`>`, `<`, `==` via `app.module.condition.Operator`) and `list.query`'s order
route through it — so `if a.age > b.age` and `order by "age"` can never drift.

The mediator owns three things only:

1. **Null policy** — both null = equal; null sorts last.
2. **Coercion** — `Operator.NormalizeTypes` (numeric widening,
   string↔number) before hitting the scalar leaf.
3. **Dispatch** — if the left value implements `IEquatableValue` or
   `IOrderableValue`, call it; otherwise forward to `ScalarComparer`.

`ScalarComparer` (`PLang/app/data/ScalarComparer.cs`) is the one legal
type-switch over raw CLR scalars (number, string, datetime, duration, bool).
It is internal; only `Compare` reaches it. A value type that owns its own
ordering/equality implements the interface and recurses **back through
`Compare`** for its children — so a nested number inside a list still
widens, and nested text still compares case-insensitively.

**`Compare.NotOrderableException`** is raised for an equality-only type
(dict has no natural ordering) or two genuinely different value types. It
derives from `ArgumentException` so the condition evaluator surfaces it as
a clean `EvaluationError` rather than an unhandled exception.

**Don't add type-specific cases to `Compare` itself.** A new value type
that has a natural order implements `IOrderableValue`; the mediator
dispatches automatically. Adding an `is MyNewType` arm to `Compare` is
the smell — a *fork* in a dispatcher; behavior belongs on the value.

## List chunk/row model and `IListLeaf`

`list.@this` stores elements as **rows** (`_items: List<Data>`), but
exposes a **flattened** public surface (`Count`, `Items`, `At`, `Locate`).
A row whose value implements `IListLeaf` (currently only `list.@this`
itself) contributes its leaves to the flat view; a scalar, dict, or table
row is one item at weight 1.

`Add` is O(1) — it appends a new row without reading the existing rows.
The flat view is computed on demand by walking rows. This means:

```
add [1,2,3] to %x%   // one row, dissolves → Count = 3 in flat view
add {a:1} to %x%     // one row, stays whole → Count +1
```

**`IListLeaf`** (`PLang/app/data/IListLeaf.cs`) is the interface a value
implements to say "I dissolve into my container list." The only implementer
is `list.@this` — adding a nested list to a list flattens it; adding a
dict stays whole. The container never asks `is list.@this` — it dispatches
to `IListLeaf.LeafCount` / `IListLeaf.Leaves`. A `table`, `dict`, or any
future collection type that wants to stay whole simply does not implement
the interface.

**List-in-list aliasing prevention (`CopyStructure`).** When `add %src%
to %target%` would store a nested list, `list.@this.CopyStructure` makes a
shallow copy (deep only for nested lists, not nested dicts). This prevents
the most common write-through: mutating the source list after adding it to
a container. Dict elements **share by reference** inside the copy — `set
%d.x% = 5` after `add %d% to %list%` mutates the shared dict. This is
consistent with JS/Python object reference semantics and is documented as
intentional; a future copy-on-write pass (branch `collections-are-data`
todo, auditor O1) will close it uniformly.

## `datetime` navigable members — `%Now.Date%`, `.TimeOfDay`, `.Offset`, `.Ticks`

`datetime.@this` exposes a set of properties that navigate to their own PLang types via dot-notation:

| Member | PLang type | C# backing |
|--------|-----------|------------|
| `.Date` | `date` | `DateOnly.FromDateTime(Value.Date)` |
| `.TimeOfDay` | `time` | `TimeOnly.FromTimeSpan(Value.TimeOfDay)` |
| `.Offset` | `duration` | `Value.Offset` |
| `.Ticks` | `number` (long) | `Value.Ticks` |
| `.Millisecond` | `number` (int) | `Value.Millisecond` |
| `.DayOfYear` | `number` (int) | `Value.DayOfYear` |
| `.DayOfWeek` | `number` (DayOfWeek enum) | `Value.DayOfWeek` |

These are C# properties on `datetime.@this`, so PLang's dot-navigation (`%Now.Date%`, `%Now.TimeOfDay%`, `%Now.Ticks%`) reaches them through the normal `Data.GetChild()` path. Each returns a born-typed Data wrapping the corresponding PLang type — `%Now.Date%` is a `date`, `%Now.TimeOfDay%` is a `time`, `%Now.Offset%` is a `duration`. Scalar members (`.Ticks`, `.Millisecond`, `.DayOfYear`, `.DayOfWeek`) return a `number`.

## A value becomes text only through Output

A value has one door for how it looks: `Output`, through a writer. There is no `Text` member and no `ToString()` for display. A duration shown as text is the duration written by a text writer, and its kind writes it (`30s` short, `PT5M` iso: `kind.Write(value, writer)`). The debugger writes values through `Output` in its Debug view, never through `ToString()`. A C# `ToString()` on a value is for nothing plang shows (item-doors 57, Ingi: "we want to avoid any ToString, debugger should also be using Output"). Text made from a value (`%d as text%`) is that value's `Output` through a text writer, not its CLR form.

**`Data.Clr<T>(fallback)`.** Added in this branch as an async companion to `item.Clr<T>()`. Used by system-variable reads and handlers that need a typed CLR value out of a `Data` without crashing on absent entries: `await data.Clr<int>(0)` returns `0` if the slot is null/absent, or the extracted CLR `int` otherwise. The sync `item.Clr<T>()` / `item.Clr(Type)` family (base throws, each type hands its backing through `ClrConvert`) remains the leaf door; `Data.Clr<T>(fallback)` is a convenience wrapper that peeks the underlying item and falls back to the provided default.
