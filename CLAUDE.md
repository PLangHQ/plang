# PLang Project

## PLang Syntax (v0.1 builder limitations)
- Cannot combine two modules in one step (e.g., `if + set` must be separate steps)
- foreach always calls a goal, does not support sub steps. Syntax: `foreach %products%, call DoProduct item=%product%`, `item=%variableName%` not `%variableName%=%item%`
- Simple set statements work: `set %step.Name% = %stepResult.method%`
- A comment line (`/ …`) describes the NEXT code line. A goal's description goes above its name; a step's comment goes above the step. Never put a goal's description under its name: it would become the first step's comment.
- A folder's docs in a plang app are `start.md` (as `Start.goal` is the entry), not `readme.md`.

## Runtime2 Conventions
- **`app/` is lowercase + singular** for PLang vocabulary (`actor`, `call`, `channel`, `data`, `error`, `event`, `goal`, `keepalive`, `module`, `origin`, `parent`, `service`, `setting`, `shortcut`, `snapshot`, `start`, `store`, `task`, `test`, `type`, `warning`) and PascalCase for C# infrastructure (`Attributes`, `Utils`). Seven engine concepts (cache, build, callback, setting, module, code, debug) live with their action modules under `app/module/<name>/` — no separate top-level folder for those. **plang's nodes are lowercase.** A concept that maps to a folder is a lowercase member (`app.type`, `app.goal`, `app.variable`, `app.module`, `app.data`, `app.actor`, their `list`, `current`, `all`, `on`), so `%!app.type["text"]%` ↔ `app.type["text"]` ↔ `app/type/item/text/this.cs`. A value's facts may stay PascalCase in C# (`Name`, `Count`, `Created`): plang reads members ignoring case, and a .goal writes them lowercase. **Nodes lowercase, verbs PascalCase:** lowercase covers a concept's nodes; methods stay PascalCase (`Start()`, `Value()`, `Add()`, `Module(name)`) — plang never calls a verb through a path, so the uppercase marks the line where C# executes. C# plumbing plang never navigates stays PascalCase (`App.Debug`); a C# keyword keeps its `@` (`app.@event`); an item's own `Type` (its type entity) stays.
- **`app.X` is the collection node, not a wrapper.** Each concept `X` exposes its collection at `app.X` (type `X.list.@this`, folder `X/list/this.cs`), owned once by the singleton `app` (or `actor` for `channel`). Select with `app.X["name"]`, enumerate with `app.X.list`. A concept that execution flows *through* also has `app.X.current` (e.g. `app.goal.current` reads `CallStack.Current.Action.Step.Goal`); a concept nothing is ever *inside* (`type`, `channel`, `module`, `format`) has no `.current`; `app.event` is the asker's actor's events (`actor.event`), and its `.current` is the event whose call is running (`%!app.event.current%`, `%!event%`). An item's moments are `%!<item>.on.<moment>%`; a variable's own are `%!app.variable["x"].on.set%`, its value's `%x.on…%`. There are no "entities vs services" — only collections, some with a current. The collection never lives on the element and is never a flat `App<Plural>` property (`AppGoals`, `AppChannels`, `AppEvents`, `AppModules` are that smell). **Registry = selection + lifecycle; all behavior lives on the element** — a type-switch (`is X.subtype`) inside a registry is misplaced behavior; push it onto the element as a virtual member. `module` is a no-`.current` service (action modules are dispatched, not navigated): `module/this.cs` = `module.@this` is the action registry reached at `app.module` (the lookup verb `app.Module(name)` stays PascalCase), no `app.module.current`.
- **`@this` convention**: Every folder's primary class is `@this` in `this.cs`. Consumers use global aliases (e.g., `global using Step = ...Step.@this;`). Within parent namespaces, use `ChildNamespace.@this`.
- **Goal properties**: `Path` (its .goal file) and `Pr` (its .pr file, whose path is `goal.pr.path`), relative; never a glued `PrPath`/`FilePath`/`PrFilePath`/`RelativePath`.
- **Step.Goal**: has `[JsonIgnore]` to avoid circular reference in serialization
- **v0.2 .pr.json format**: single file with all steps
- **Lazy params**: Source generator emits a `partial class` extension on the action record itself (no separate `*__Generated` record) — `Resolve` works each parameter out once, as a `Data<T>` from `action[name].Data(context).As<T>()` (`PLang.Generators/Emission/Property/Data/this.cs:167`; a `%var%` inside it is read at `Value()`, not before), then makes the handler through one private constructor that takes every parameter (`Emission/Action/this.cs:119-142`). A property has no initializer; the public `(context)` constructor sets each to its fallback. The catalog element keeps one `Resolver` per class, made at the class's first run with its module's System context and never run itself (`goal/step/action/this.cs`, `Resolver`); a parameter the step does not hold costs no row. The class also says its options (`ICodeGenerated.Property`, written by the generator), which the module's action asks for at the first need and keeps; nothing reflects the class for them.
- **Return early.** A guard that ends a method returns first; the rest of the body is never nested inside an `if`. Write `if (!result.Returned) return result;` then the work, never `if (result.Returned) { … } return result;`. The codeanalyzer flags the nested form in every file a branch touches.
- **A reference has one definition: `app.type.item.variable.parser`.** Never write a regex (or a hand scan) for `%…%` — ask the parser (`new parser(text).Variable`, `.Read(at)` for one at a position, `.Path()` for a path from a value), or ask the value (`item.Variable` / `HasVariable`). A variable is `Text` + `Code` (its hops: `variable`, `property`, `index`, `method`); it reads through `Start(context)` and writes through `Set(value, context)`. The variable store (`context.Variable`) takes root names only — a path goes through a variable. A stored row writes its `"variable"` list; an authored marked row without it is PrFormatOutdated.
- **Action naming**: one partial class per action, named for the action in PascalCase and tagged `[Action("set")]` — `Set`, `Save`, `Add`, `Call` (`module/variable/set.cs:16`, `goal/call.cs:12`, `math/add.cs:6`); no `Handler` suffix. An action's entry method is `Start()`; the generated dispatcher is `ICodeGenerated.Start()`, an explicit interface member, so it shares the name in one partial class — start an action through `action.Start(context)`, never the class directly.
- **`ICodeGenerated`**: added automatically by the source generator — handlers never implement it directly
- **Data flows as far as it can.** A carrier (`data<T>`) is passed on whole — to an owner, a value, a constructor — and opened only by whoever needs the value, when it needs it. Don't open a slot to hand its value on, and don't open it because a later owner will need it. An owner's operation never takes CLR primitives (`string`, `bool`, `int`); the CLR lowering happens only at the real boundary inside the owner (the System.IO call, the .NET API).
- **`Data`**: universal result type with `Value`, `Properties`, `Error`, `Success`, `Ok()`, `Fail()`, `Merge()`. Extended via Properties.
- **Action `Start()` returns are typed via the signature.** `Task<Data<T>>` for concrete T (catalog: `→ returns T`), `Task<Data<object>>` for genuinely polymorphic returns (catalog: `→ returns data`), bare `Task<Data>` for forwarders that return a `Data` produced elsewhere (`goal.call`, `llm.query`, `output.ask`, condition evaluators); the catalog reads it as `→ returns item` (the module's action answers it as `Return`, `goal/step/action/this.Schema.cs`); no separate `Type=` parameter — the `Data<T>` wrapper carries it. **Footgun:** `data.@this<T>`'s implicit operator `@this<T>(T value)` silently double-wraps when `T = object` and the source is itself a `Data` (`Data<object>{ Value = Data<bool>{...} }`). For polymorphic forwarders (`goal.call`, `llm.query`, condition evaluators) that return a `Data` produced elsewhere, stay on bare `Task<Data>`; for owned-construction actions, use `data.@this<object>.Ok(value)` — never `return innerDataInstance;`. Full rule: `Documentation/v0.2/data-internals.md` "returns are typed — and the `Data<T>` implicit-operator footgun".
- **Truthiness — `IBooleanResolvable`.** A value's boolean meaning belongs to the value, not to `Data`. `Data.ToBoolean()` is the sync fallback (null/false/0/"" falsy); do **not** add type-specific cases. A type that knows its own truthiness implements `app.data.IBooleanResolvable` (`Task<bool> AsBooleanAsync(context)`) — `path` does, where truthiness means "does the resource exist" (stat for `FilePath`, HEAD for `HttpPath`). Because the probe can be I/O, the condition-evaluation pipeline is **async**: `IEvaluator.Evaluate` returns `Task<data<bool>>`, `Operator.Evaluate` is `Func<data?, data?, context, Task<Answer>>` (`data/Operator.cs:83`), and `assert.compare` asks the same operators. A new operator or evaluator must `await`. Full rule: `Documentation/v0.2/data-internals.md` "Truthiness — `IBooleanResolvable` and async condition evaluation".
- **Empty and equal are the value's own answers.** `is empty` asks `data.IsEmpty()`, which asks the value it holds; a type that can hold nothing (no characters, no rows, no bytes) overrides `item.IsEmpty`, every other never is. 0 and false are never empty, so emptiness is not "not truthy". A type with an `Equals` of its own compares in one private place, which both `Order` (what a step asks) and `Equals` (what .NET asks) ask, and its hash agrees with its `Equals` (`number` keeps two). A new type gets its row in `EveryTypeTests`.
- **A value never changes.** A change makes a new value, and only the variable (or container slot) changed points to it: `set %y% = %x%` shares and copies nothing, `set %x.total% = 9` leaves `%y.total%`. A list's or dict's change member answers the new value and leaves `this` as it was, so its answer is taken (PLNG006 fails the build on `list.Add(x);`). A program's own list (`list.structure<T>`: steps, actions, the type list) is no value and changes where it stands.
- **No `Async` in a name.** Nearly everything in the runtime is async, so the suffix says nothing: `Sign`, `Verify`, `Get`, never `SignAsync`. A file a branch touches drops it (the boy scout rule).
- **Action prose lives in markdown, not attributes.** Class shape (parameters, types, modifier role, defaults) goes in C# attributes on the action handler. **Prose** (Description, Notes, Examples) goes in `os/system/modules/<module>/{module,<action>}.{description,notes,examples}.md`. `[Description]`/`[ModuleDescription]`/`[Example]` are not attributes on a handler. Per-action Notes/Examples render in the writer's Properties call (one `llm.query` per goal) **only for the actions the decider listed for a step**; `os/system/builder/llm/Properties.llm` keeps only the cross-cutting kernel. Each catalog element exposes its teaching as lazy file items (action: `PLang/app/goal/step/action/this.Schema.cs`; module: `PLang/app/module/this.cs`) under `os/system/modules/<module>/` — an absent file is falsy; there is no load-time orphan scan. Full guide: `os/system/modules/catalog.md`.
- **No `System.IO.*` reaches in production C#.** Filesystem access must go through `app.type.path.@this` verbs (`Read`, `WriteText`, `WriteBytes`, `List`, `Stat`, `ExistsAsync`, `MoveTo`, `CopyTo`, …) — `path.Read` lands a reference (`file`/`url`/`directory`), its content the reference's value and its raw bytes `content.Content(context)` (`type/item/content/this.cs`, the base of `file` and `url`). A value that is plain bytes says so with `item.Plain` (binary's bytes; null for every typed value): a file takes plain bytes as they are, whatever its name, and writes any other value in its format. Every verb asks `path.Authorize(verb, context)` first (`type/item/path/this.Authorize.cs`), the only thing stopping out-of-root reads/writes. It answers the place it judged (`path.file.place`), or the answer to hand back whole: a refusal, or a question that still waits. Open it with `.Use<Place>(place => …)`, never by its `Success` alone. What touches the disk takes a place (`IsFile`, `IsFolder`, what a link says, `Add` and `Remove` take any file path); only the path calls the filesystem's methods (PLNG007), and only the gate makes a place (PLNG008), both build errors. `System.IO.File`, `System.IO.Directory`, `System.IO.FileInfo`, and `System.IO.Path.Combine`/`GetDirectoryName`/`GetFullPath`/… are banned. A handler reaching there bypasses the permission gate, which judges what the app may do, whatever the actor (`Documentation/v0.2/filesystem-permission.md`). Filesystem paths live as `path.@this` in interior C#; `string` only appears at the perimeter (CLI args, JSON-on-disk shape); the app's anchors are paths, `app.filesystem.root` and `app.filesystem.os` (`%!app.filesystem.root%`, `%!app.filesystem.os%`). The crossing rule: `path.Resolve(rawString, context)` once at the perimeter. Build-time gate: PLNG002 at **error** severity — PLang and PlangConsole build with zero PLNG002 diagnostics, and any regression fails compilation. Exempt: `app.type.path.**` (verb surface uses System.IO after the gate). `System.IO.Path` (name math and the separator constants) is reached only through `app.Utils.PathHelper`. `.Absolute` discipline: what opens by a name itself (sqlite, `Assembly.LoadFrom`, a program's start, Chromium) asks `path.Authorize(verb, context)`, takes the `Absolute` of the place it answers, and calls `filesystem.Look(place)` right before the name is used. Full rule: `Documentation/v0.2/bans.md` "System.IO Is Banned in Production C#".
- **Data is not enveloped.** Data IS the wire shape: `{type, value, property}`, inside its signatures. What is on the value (`%x.note%`, `property`) is signed and sent. What is about it (`%x!note%`, `properties`) stays in the app: written and read only in plang's own store, a saved run and a value closed with the app's own key; anywhere else a `properties` field is skipped, never believed. Do not introduce parallel wrapper types ("Envelope", "Wire", "Wrapper") for Data's serialization shape; the wire shape is Data's own shape with `[Out]` filtering. If you find yourself building a parallel type to bypass `[JsonIgnore]`, the right answer is to add an `[Out]`-aware filter and let the Data write itself (the **envelope** smell below). The single wire serializer is `application/plang`; the plang format signs at every send and `.plang` save, in its encode, on a copy, over the signatures the Data holds (`app/type/item/wire/kind/plang/this.cs`; `app/data/Wire.cs` only reads) — owners sign nothing at egress boundaries. The value slot is built via `data.Normalize(View) → IWriter`, so a new domain type ships by tagging the members that should show: `[Out]` (the wire), `[Store]` (persisted), `[Debug]` (a dump). An `item` structure is then written as that tagged bag by the base `Output` — no override, and **do not** add a `JsonConverter`. A type that writes its own flat form (a path's location, an error's shape) states `Output => Write` once on its base. A type from the assembly that tags nothing for a view is refused on the wire (`NoWireContract`) and written by its name in a dump — a runtime structure (actor, binding) is never walked. Full background: `Documentation/Runtime2/data-spec.md` §15a + §16 + §16a, `Documentation/v0.2/callbacks.md` "Signed at every send — the plang format does it", `Documentation/v0.2/wire-serialization.md` "Domain types ride the wire as property bags".
- **No name is accepted from outside.** Who somebody is, is their public key and nothing else: a name somebody gives themselves (an identity's, a key's) is never to be sent, and never to be taken from what arrives, since anyone can call themselves "Ingi" and a person would believe it. A name is given here, by this app's own people, to a public key they know. Where a person is asked to trust somebody, they are shown the public key; an app that asks for a permission is shown by the folder it is in, which it can't make up (never by a name it chose, nor by its bare key, which tells a person little). A value that crosses is likewise named by its receiver, never by the wire (`plang`'s `Decode`). An identity's and an encryption key's `Name` is `[Store]`, never `[Out]`: kept in the app's own store, and in nothing a step sends or saves to a file.
- **A program's error answers; it travels as an exception only where no result can.** A method that can return a result answers `Fail`/`FromError` with the error's own key. Only where no result can be returned (a constructor, a stream callback, a member with no Data return) does it throw — an `app.error.AppException` (or subclass) carrying its `Error` whole: `throw new AppException(error)`. Every catch answers `ex.Error` (a `catch (AppException ex)` clause, no `is`/`as`/`switch` inside a general catch). `Error.FromException(ex)` is the one door from any exception to an Error: a carried one comes back whole, anything else is `ServiceError` (500) naming its C# type in the message — never a key built from the class name. **Never crack a caught Error** into message/key/status to rebuild it: answer it whole, or make your own Error holding it as its cause (`Error.list`); the frame's `Record` already stamps where it happened. A throw that stays a plain .NET exception means plang itself is broken (a constructor guard, a boot invariant).
- **A value always writes itself.** Every write is `value.Output(writer)`: `item.Output(writer) => writer.Write(this)`, non-virtual, and each writer hands the value itself, typed, so C# picks the value's overload for that writer (`Write(IWriter)`, its own write; `Write(text.Writer)` and `Write(formal.Writer)` only where a value looks different, e.g. a type in text is its word `list<path>`, an action in formal is its call). The code for a look lives in the value's own class. A writer is made with its view (`View.Store`, `View.Out`, `View.Debug`, constants) and its asker (`writer.Context`, never null); no value reads the view: the view shows its tagged members and decides whether a value that holds variables is kept as written (Store), used (Out), or both (Debug: `as written → value (type)` or `not set`). **A kind never writes**: a kind whose difference is how its value is written (duration's `short`/`iso`, size's `iec`/`si`) is a subclass of its type that writes and parses itself; any other kind (a number's precision, a file format) stays a kind and writes nothing. A C# object that isn't a plang value is written by the value's own walk over its `Host`'s tagged members. A value's content is opened at the last moment by the layer that sends it out (the channel), never inside the value's own write.
- **A step that takes a value out of the program asks `View.Send`.** A request, a file, a program's input, a setting: the value is judged once (`View.Send.Judge(data, context)`), and what it answers is written in the view it answers, never read from the slot again. A secret the step names goes with its characters; one inside something bigger stops the step and is named (`SecretInside`). What is shown (output, an error, debug, an llm message) is written in `View.Out` and gives `****`. A sender that doesn't ask sends `****` with no error. **Never take `ToString()` for a value's text**: ask its `Letters`, which stop at a secret. Full rule: `Documentation/v0.2/sensitive.md`.
- **A real key never reaches a test or a log.** Check whether one is set with `[ -n "$NAME" ] && echo set`, never by printing it or a part of it. A test that needs a key's value (to send it, compare it, show it masked) sets its own made-up one: with none set, plang takes the container's real key from the environment. A test that only asks the llm sets none (see "A test's LLM answers").
- **No `Console.*` writes in production C#.** Channels exist to make I/O redirectable; `Console.WriteLine`/`Console.Error.WriteLine` bypass that. Diagnostics → `await context.App.Debug.Write(...)` (debug channel, gated on `--debug`). User-facing chatter → `await context.Actor.Channel[global::app.channel.list.@this.Output].WriteText(...)` — the list selects (`this[name]` for the defaults, which `Verify` guarantees; `Get(name)` null on a miss for a user-named channel), the channel writes (`WriteText`/`WriteAsync`); do **not** route through `Debug.Write` (its `IsEnabled` gate would silence it without `--debug`). Interactive prompts use a two-call pattern across the split `output`/`input` pair (write via `output`, read via `StreamReader(input.Stream, leaveOpen: true)`). Permitted exceptions: `Console.IsInputRedirected`/`IsOutputRedirected` (queries, not writes) and `PlangConsole/Program.cs:24` (process-boundary last resort if channels failed to wire). Full rule + test-fixture pattern: `Documentation/v0.2/bans.md` "Console.* Is Banned in Production C#".
- **A flag is false by default.** A bool option (action or setting) is `[Default(false)]` and named for what the words say to turn it on (`Parallel`, `Descending`) — never the opposite with `[Default(true)]`, never a negated name (`DontWait`). The builder writes a property only when it thinks the step names it, so a default-false flag left out means what the step said; a default-true one invites a false the step never said. When the common case is "on" (keep empty pieces, use the cache), the option is a choice whose values name both behaviours, the common one the default (`Empty: keep | drop`, `Empty=drop`) — never a default-true bool, never a two-word flag (`DropEmpty`). Full rule: `Documentation/v0.2/conventions.md` "A Flag Is False By Default".

## OBP Shape Smells (audit before writing or reviewing C#)

**Patterns before smells.** Before writing or proposing a shape, name the OBP pattern it follows (`Documentation/v0.2/obp-patterns.md`: saved data maps by a view and its tags; a type per kind, decided at birth; a choice belongs on the element; whoever numbers it finds it; a birth fact, not a search; a compound name is a dot path; one door; the value answers; a reader never answers another type; one concept, one birth method; the first asker loads it; one question, one answer, on the element; another module's options are its setting class). Every proposal and review opens with it; a review's findings are numbered by pattern.

When reading or writing C#, check the diff against the named smells. A hit means the shape is wrong and the fix is structural, not a line edit. Names are canonical — cite findings by name; worked examples and grep tells live in `Documentation/v0.2/obp-smells.md`.

**Shape:**
- **glued name** — a compound camelCase name (`ListName`, `buildExecutionPath`). Write it as a dot path, one word per segment (`setting.build.execution.path`), and check it navigates: each segment an owner whose member is the next. A path that doesn't navigate (`list.name`: a list has no name) is a flat copy or a misplaced member; the dot path shows the real owner (`list.variable.name`, so take `list`).
- **creative name** — a variable, field or parameter named for its role or its origin instead of what it holds: `declared` for a type, `held` for an action, `wrapped`, `fresh`, `incoming`. Name it what it is: a type is `type`, an action is `action`, a value is `value`. Two of a kind in one scope are told apart by what they are (`type` and its `kind`), never by an invented adjective. A concept that has a name keeps it all the way down: `file.append`, `path.Append`, `kind.Append`, never `Added` at one level because it does only a part of it (its summary says which part). A new word is only for a thing that is new.
- **naked collection** — bare `List<T>`/`Dictionary`/`HashSet` as public state; its add/lock/evict discipline lives in other files. Fix: its own `X.list` type (private backing, own `Add`, `IReadOnlyList<T>` surface), exposed as a **singular** property naming the concept (`callStack.Error`).
- **middleman** — a parent proxying what it owns (`AddError(...)` wrapping `Error.Add(...)`). Expose the node; domain operations belong on the collection type, never on the parent.
- **cross-file lock** — `lock (other.X)` taken from outside `other`'s class; the type that owns the data isn't the type that owns the discipline.
- **stored twice** — the same logical thing held in two types with overlapping meaning (similar names, same element type, same role). One `X.list` under the concept; never a domain word for the container (`trail`, `ErrorLog`).
- **split lifecycle** — allocate-here / mutate-there / clean-up-elsewhere; one collection's life across three files.
- **flat copy** — holds a reference AND scalar mirrors of properties reachable through it (`Foo Foo` + `Path`/`Name` copies of `Foo.X`); the mirrors drift and every construction site double-pays. Route through the reference; keep at most one summary field for the null-reference failure path.
- **raw hand-off** — producer returns raw, every consumer applies the same transform (`.TrimStart('/')`, `.ToLowerInvariant()` at 3+ sites). The discipline belongs on the owner (`Goal.RelativePath`). Grep: `\.{PropertyName}\.(TrimStart|TrimEnd|ToLower|ToUpper|Replace|GetDirectoryName|Substring|Split)`.
- **stray helper** — `Helper.X(thing)` that should be `thing.X()`; a method that missed its type. Every private static helper in a class is a suspect.

**Value layer:**
- **broken seal** — a courier (a handler forwarding Data, variable memory, callstack, channel routing, signing, the wire envelope) reads `data.Value as/is X` mid-flight. Only leaves open the package: handlers declaring a typed `Data<T>` slot, and the value's own per-format serializer. Grep: `\.Value (is|as|switch)` outside files declaring `Data<T>` parameters.
- **opened box** — a leaf cracks carriers into primitives for a helper (`number.Round(await Value.Value(), await Decimals.Value())`); the fix is "Data flows as far as it can" (Runtime2 Conventions): `await Value.Round(Decimals)`, `await A.Resize(Width, Height)`.
- **clr leak** — `.Clr` lowering anywhere but a real .NET/3rd-party/storage boundary; high `.Clr` density means a CLR-centric design.
- **late stamp** — construct-then-stamp (`new X(...) { Context = ... }`, `Context ??=`); context is a private non-nullable field set at construction.
- **envelope** — a hand-built wrapper around Data's shape to carry what `[JsonIgnore]` keeps off the wire or out of the store (`new Dictionary<string, object?> { ["Value"] = …, ["Model"] = … }`, unpacked by `entry.Name == "Value"`); the field list is rewritten at every pack/unpack site and the value is often kept twice. Store the Data whole and tag what persists (`[Out]`/`[Store]`); a module wrapping Data to cache it is doing the cache's job. Tells: `["Value"]` or `Name == "Value"` outside `app/data/`.

**Design alarms:**
- **fork** — two execution paths for one operation: behavioral `if`/`switch`, generic fallback beside per-type handlers, type-switch in a registry (push onto the element as a virtual member), optional-override branch.
- **eager placement** — something prepared at a moment instead of loaded by its first asker: filled at start or launch, made at birth, pushed into another object's list when something is bound, or "this caller is sync, so it can't load". Fix: lazy — the first ask loads it, whoever asks; what is added later joins only what is loaded (pattern 11).
- **second answer** — two or more members answering one question (`Has` beside `For` beside `Is`), a special method only one caller uses, an `is X` inside an answer about the item it is handed, or a second accessor beside a door. Fix: one member on the element the question is about, each kind overriding it (pattern 12).
- **verb+noun** — any compound name where one half is a verb (`BuildTypeEntries`, `CoerceToKind`, `GetParameters`); only boolean `IsX`/`HasX` are exempt. Never allowed — always diagnostic of an object doing another object's job or proxying what should own itself.

**Branch rules:**
- **The boy scout rule.** A file a branch touches is left better: its older smells are fixed in the branch, not deferred as "pre-existing". A reviewer's scope is every file the branch touched, read whole, not only the diff's lines; it marks an older finding with the commit it came from. A fix is scaled to its smell (a rename where a rename does it). Only a file the branch never touches leaves its smells to another branch.
- **No runtime code for tests.** A production member that only tests call is removed with the tests that exist for it; a test of real behaviour reaches it through the door production uses.
- **A run never writes an object its app shares.** A sub app's types, actions and goals are layers over what it's made from (`Documentation/v0.2/apps.md`), so a shared entry is every app's: what a run adds goes to its own layer or its own context, never onto the shared object. An event bound while a program runs is held on the actor that bound it (`actor.event`), never on the shared item; a sub app takes in its maker's events on its events' first ask, each as its own inherited event, and nothing it binds reaches its maker. A type takes no history. The only writes onto a shared object are caches that give every app the same answer (a kinded type made once, a kind coined once).

If removing one line of choreography requires editing three files, those three files are one missing type.

Full catalog with worked examples: `Documentation/v0.2/obp-smells.md`. The pattern (3 laws + rules): `Documentation/v0.2/object_pattern_formal.md`. Audit procedure: `Documentation/v0.2/obp-scan.md`.

## The locked core

Ingi has **locked the core's surface.** These are the load-bearing shapes the rest of the system is built on, and their surface does not change without his say-so:

- **`app`'s members;**
- **the type system** — `type`, `type.list`, `kind`, `property`, and `item`'s base virtuals;
- **the serializer** — the readers and writers, `IWriter` / `IReader`, `format`, and `Wire`;
- **`data`;** **`channel` and `stream`;** **events** — the event door (`event.on`), the core events and `[Events(...)]`; **call and variable memory;** the **module registry and catalog;**
- **the core value types' public surface** — `text`, `number`, `bool`, `list`, `dict`, `path`, `datetime`, `duration`.

**Inside them, behaviour fixes and private refactors only.** An **addition** to any locked surface — a member others call, a virtual, an attribute, an interface member, an `app` property, a new core type, a plang-visible member — is **a short proposal to the architect, who brings it to Ingi; nothing is built before his yes.** Do not add to a locked surface on your own judgement, however reasonable the addition seems.

**New needs go to the edge, not the core:** a module owns its own types, and a module declares its own events. Reach for a module-owned type or a module-declared event before you reach for the core.

**The teeth:** a surface golden runs in the gate; a change to a locked surface fails the build until it is re-pinned **with the decision that approved it.** An unapproved surface change cannot merge.

## Source Generator
- PLang.Generators: netstandard2.0, IIncrementalGenerator
- OBP shape: entry `PLang.Generators/this.cs` → `Discovery/this.cs` (Roslyn boundary) + `Emission/Action/this.cs` (per-handler) + `Emission/Property/{Data,Code}/this.cs` (polymorphic per-property)
- **Property kinds (PLNG001 build-time gate)**: action handler properties must be `Data<T>` (or plain `Data`) or `[Code] T`. Anything else fails the build with `PLNG001`. For parameters that *name* a variable (write targets, read-by-name lookups: `variable.set`, `list.*`, `loop.foreach` ItemName/KeyName), use `Data<app.type.item.variable.@this>` (`module/variable/set.cs:81`); the use site reads it with `await Name.Value()` and navigates its `Code` (a variable's hops).
- **Incremental cache**: `ActionClassInfo` is a record with `EquatableArray<T>` collections (no `IPropertySymbol` references) so Roslyn cache hits on semantically identical inputs. Tracking-name constants on `PLang.Generators.@this` exist for `IncrementalCacheTests`.

## Key Files
- PlangConsole is the executable project (not PLang which is a library)
- os/system/builder/*.goal — the PLang builder written in PLang
- PLang/app/this.cs — the app, root of every concept (`app.@this`)
- PLang/app/goal/this.cs, PLang/app/goal/step/this.cs — goal and step
- PLang/app/module/<module>/<action>.cs — action handlers; PLang/app/module/IClass.cs, ICodeGenerated.cs — handler interfaces
- PLang/app/data/this.cs — Data, the universal result and value carrier
- PLang/app/type/this.cs, PLang/app/type/list/this.cs — the type system and the app's type list
- PLang/app/GlobalUsings.cs — global type aliases for @this classes
- PLang.Generators/this.cs — source generator entry point (`Discovery/`, `Emission/Action/`, `Emission/Property/{Data,Code}/` underneath)
- For full OBP details: `Documentation/v0.2/object_pattern_formal.md` (3 laws + rules), `Documentation/v0.2/obp-smells.md` (named smell catalog)

## Build
- Always run `plang build` without specifying a goal name — it builds everything
- NEVER delete .build folders
- NEVER hand-edit a `.pr` file, by any tool, even to fix only a path. A `.pr` is what the builder writes. When a rebuild can't reproduce one, report it and leave the file as built.
- The executable is `PlangConsole/bin/Debug/net10.0/plang` (`plang.exe` on Windows)
- Don't use Select-String in bash — it doesn't work
- **A step builds wrong: read the whole prompt first.** Before a sentence of teaching is added, read everything the decider or the writer was sent for that step, as rendered: is something in it wrong, out of date, against something else in it, or said twice? Fix that first, and say in the report what was found.
- **Two actions told apart by their examples use the same variable name in both** (`if %report% exists` beside `if %report% is set`), so only the words differ. A name that stands in one action's examples alone is learned as a sign of that action. And a teaching is counted on names its examples don't use.
- **How a build answer is judged** (what Cover, Agree, the decider's stage 2 and the step-fixer refuse): `Documentation/v0.2/build-checks.md`.
- **Teaching-edit rule:** a commit touching `os/system/modules/**/*.md` **or `os/system/type/**/*.md`** re-runs the decider fixtures (`PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests`) and the page goldens (`ModulePageTests` / `TypePageTests`), re-pinning each it moves (a type's description is in the decider's prompt C, so it moves the decider pin too). Run the Explicit `AcceptTheFixture` against the test binary to re-pin, and read the diff before committing a moved pin — a re-pin made under load can capture a worse answer. (`build-checks.md`.)

## Running plang Tests

- All plang tests live under `test/` (lowercase). Never under `Tests/`, `tests/`, `.bot/`, `.build/`, `os/`, or any other tree. Folders inside are singular, and a test lives at the path of what it tests (`test/module/on/cache/`, `test/app/type/`) — never in a folder named for a branch or stage.
- A plan's validation tests live in their own folder, `test/plan/<id>/` (id = the plan's branch), each at the path of what it tests; the plan's index is `test/plan/<id>/start.goal` (each behaviour a comment, the step under it runs its test). Tests that aren't a plan's stay in the concept tree (`test/module/on/…`).
- **Everything a plan shows under "What the developer sees" gets a plang test**, one behaviour in each, written in words as a developer writes it (formal only for what no words can say) and built by the builder. C# tests keep the edges and the refusals. A new action, or a new way to say one, comes with its plang test on the same branch.
- When a plan is done, its tests move into the concept tree at the same path (`test/plan/<id>/module/on/cache/X` → `test/module/on/cache/X`); `start.md`, `start.goal` and `done.list` stay as the plan's record, so `test/plan/` holds only plans in progress. A moved test's `.pr` is rebuilt by the builder, never hand-edited.
- When running `plang --test`, change directory into `test/` first so discovery is bounded to the canonical location:

  ```bash
  cd test && ../PlangConsole/bin/Debug/net10.0/plang --test
  ```

  Running `plang --test` from the project root will surface stale `.test.goal` files under `.bot/` (old bot output) as failures or stale entries — those aren't real test results.

  To run some of them, hand the test list where they are: `--test.list=module/math`, or several, `'--test.list=["module/math","module/list"]'` (the same write as `--test={"list":[…]}`). A goal word under `--test` is refused.
- **A test runs as close to a real run as it can.** Test mode changes only what must change (stores in memory, no network for the llm); what a real run shares, a test shares: within one test, apps on one folder open one store, as they open one `.data` on disk. A difference from a real run is a bug in test mode, not a test's opt-in setting.
- **C# tests: use `./dev.sh test <ClassName>`** (e.g. `./dev.sh test ModulePageTests`). It builds only the needed test project (and its `PLang`/`Shared` refs — it **skips PlangConsole**), then runs that test binary directly with a TUnit filter. Do **not** use `dotnet run --project PLang.Tests`: the aggregate project isn't runnable, and a per-project `dotnet run` is 90s+ every call (restore + build + run). `./dev.sh test` with no filter runs the full C# sweep; `./dev.sh build` is the incremental build alone.

### Stale-binary trap

`plang --test` uses `PlangConsole/bin/Debug/net10.0/plang` — a pre-built
executable, **not recompiled per session**. Bot runners inherit this binary
across sessions. Phantom failures with shapes like `Action '<module>.<action>' not found`
or `(null)` reads of `%!<infra>%` properties — for symbols that exist in
source on the current commit — mean a stale binary scanned via reflection,
not a real bug.

Before claiming any PLang test result, rebuild PlangConsole first:

```bash
./dev.sh build   # incremental build of the test projects + PlangConsole; skipped when nothing changed
cd test && ../PlangConsole/bin/Debug/net10.0/plang --test
```

The C# suite is immune (`./dev.sh test` rebuilds the changed project before running).
Only `plang --test` is exposed to the trap.

Do **not** delete `test/**/.build/` — those are tracked `.pr` files, not
build artefacts. The "NEVER delete .build folders" rule above applies.

### A test's LLM answers

- A test that asks the llm reads its answers from a file beside it (`X.test.goal` → `X.test.llm.json`), committed with the test. A question not in it is asked live once and added; a passing run keeps the file to what it asked. So `plang --test` runs the llm tests with no key and no network, on every commit.
- A changed prompt is a new question: run the test once with a key to record it, and commit the file with the change.
- The gate runs them once live, `--test.setting.llm=live`, which asks OpenAI and writes nothing: it checks OpenAI still takes the requests.
- The file keeps the request body and the response, never a header (so never a key). It is written by the run, not by hand. Full rule: `Documentation/v0.2/building_plang_tests.md` "A Test's LLM Answers".

## Speed record
- `Tools/Bench/run.sh` measures, gated on the machine's load: a sub app's and a root app's birth (time, bytes), a request app (time, bytes) with its held memory after 3,000 requests, `plang --test`'s time, the C# sweep's time, and the C# build (clean and incremental). Each run appends a row to `Tools/Bench/record.md` (date, branch, commit, load, each number); each number's noise band is at the record's top. A whole run is about 5 minutes and calls no OpenAI (no key, the llm tag left out).
- `run.sh` runs with `DOTNET_TieredPGO=0`: tiered PGO allocates by timing, so one binary's bytes move by ±250 KB between runs. Bytes are stable with it off; times are then not production times, so a row is compared on time only with rows measured the same way (`record.md` marks the change).
- Codeanalyzer runs it at every review, **the parts the diff touches** (run.sh's header says which: a package-only diff skips birth and request), and compares with the last row recorded on the branch's parent and with the lowest row on record for that number (measured the same way), since growth inside the band adds up over branches. What has grown is told by its parts, and each part goes or has its reason in the branch's decisions; "inside the band" is no reason. The two 300 s rests (`BENCH_REST=300`) only for a diff that touches the store, its pool, or what a request app holds. A number outside its band is a finding: blocking unless the branch's decisions explain it. Held memory that grows with the request count always blocks.
- **A byte pin guards its claim.** A C# test that pins allocated bytes sets its bound between the two states it tells apart: the bytes with the change and without it (a step cache not made at birth: 38,912 against 86,036 → `< 60,000`). Never "measured plus a few percent": bytes move with process order and with what else the sweep ran. Drift inside a band is the bench's (`Tools/Bench/record.md`), not a test's. A pin that guards a small saving inside a whole run measures the saving at the ask itself.

## How a branch is worked

**The lighter way is the default** (Ingi, 2026-12-28):

- **Only what the plan says.** What else is found goes to `.bot/architect/backlog.md`, unless the branch caused it. The boy scout rule still holds for the files it touches.
- **Tests first.** The test designer writes the plan's; a small fix's test is the coder's own, seen red before the fix.
- **One review, at the end.** Security and the auditor only where permissions, keys, signatures or what comes from outside are touched.
- **What hangs on the LLM is measured first,** then built.
- **One full test run per commit.** The coder's `./dev.sh full` on the last commit is the gate, reported with its counts and its reds by name. Nobody runs it again on the same commit; the tester checks what that run can't say.
- **A small branch gets two hours.** When they are up, the architect stops and tells Ingi what is left and what could be dropped.

**The heavier way** is a review after each stage before the next one starts, with security in from the design on. A branch needs it when a mistake early on is built on by all that follows (a new shape in the locked core, as `schema` was), or when it is hard to take back (encryption, permission, how data is saved). Size alone is no reason: a large branch is cut into small ones. The architect says at the branch's start which way it goes, and why.

## Mutation Testing (announce first)

Before editing production source to run a mutation/deletion test — deliberately
breaking behavior to confirm a test catches it — say so in plain text first:

> **Mutation test:** about to temporarily edit `<file>` (`<what changes>`) to
> verify `<which test/finding>`. Will revert immediately; nothing committed.

This is a legitimate and expected technique (testers, reviewers). The
announcement exists only so a watching human never has to wonder whether a
source edit to a security-relevant file is intentional. Rules:

- Announce **once** before a batch of mutations, not per file.
- Always revert before moving on; end with `git status` clean.
- Never commit a mutation — source stays untouched in the final diff.

## Debugging
- `plang --debug` — debug all steps
- `plang --debug.setting.goal=Start` — debug specific goal (a debug setting alone switches debug on)
- `plang '--debug.setting={"goal":"Start","step":3}'` — debug specific step (several options at once: a dict at the setting's path)
- Any setting from the command line: `--<path>=<value>`, `app.` optional: a path on the app, written as a `set` step writes it (`- set %!app.<path>% = <value>`). `--channel.setting.format=plang`, `--build.setting.cache=skip`, `--test.setting.parallel=1`; a module's setting goes through the registry: `--module.llm.setting.cache=skip`. A bare `--x` on an object is `--x.enabled=true` (`--debug`, `--build`, `--test`); a setting written on one turns it on too, so `--debug.setting.goal=Start` alone debugs. A path no setting takes is refused, and so is a value given to a mode word (`--debug=Start`: write `--debug.setting.goal=Start`).
- The full property bag: `characters/coder/memory/cli_reference.md`.

## Learning
- When corrected about PLang architecture, **add the insight to `Documentation/v0.2/good_to_know.md`**
- Read `good_to_know.md` before making architectural assumptions

## Proposing CLAUDE.md / character changes

Do **not** edit CLAUDE.md or character files directly. Two reasons:

- **Agent-level `CLAUDE.md` files are overwritten on next restart** — edits are silently lost. (This applies to per-agent CLAUDE.md, not this repo CLAUDE.md.)
- **`characters/*/character.md` is read-only** on most workspaces (`EROFS`).

The repo `CLAUDE.md` you're reading right now does persist, but it's docs-owned — same proposal workflow.

**To propose any change** to a CLAUDE.md or character file, append to `.bot/<branch>/claude-md-proposals.md`:

    ## <author> — v<N> — <date>
    **Target:** <path>
    **Why:** <one paragraph — what gap, what evidence, why now>
    **Proposed change:** <exact text to add/replace, in a fenced block>

See prior branches' `claude-md-proposals.md` files for examples. Docs picks proposals up during a docs pass and applies the ones that hold up.

**Reviewer bots** (codeanalyzer, security, tester) do NOT propose CLAUDE.md changes on their own — only on explicit user request after a real incident on the branch. When filing under that exception, note it in the proposal footer.

## Todo Capture
When the user writes "todo:" or "dodo:" (typo), append to `.bot/architect/backlog.md` with date and context. Ask at most one clarifying question. Accept dismissals ("n", "no", "nah", "neibb") and move on.
