# PLang App Architecture

## Overview

PLang App is built on the **Object-Based Pattern (OBP)** — objects own their data and behavior, the object graph IS the architecture, and everything flows as `Data`.

The runtime has one root: `App`. Everything hangs off it. Navigate to what you need. No service layers, no dependency injection, no parameter threading.

```
App
  .System / .Service / .User    — Actors (execution identities)
  .Goals                        — loaded goals
  .Modules                      — action registry (dispatcher)
  .Channels                     — named I/O streams
  .Providers                    — pluggable implementations
  .FileSystem                   — sandboxed file access
  .Events                       — app-level lifecycle hooks
  .Config                       — goal-scoped settings
  .Cache                        — step result cache
  .Types                        — PLang names <-> CLR types
  .Navigators                   — per-type Data navigation
```

---

## Everything is Data

`Data` is the universal type. Every value in the runtime — variables, file contents, HTTP responses, errors — circulates as `Data`. Created at the boundary where the value originates, it flows through every layer unchanged.

```csharp
public class Data
{
    string Name            // variable name
    object? Value          // the actual value
    Type? Type             // PLang type descriptor ("string", "image/jpeg", etc.)
    Properties Properties  // child properties (extensible metadata)
    IError? Error          // if this Data represents a failure
    bool Success           // Error == null
}
```

**Factory methods**: `Data.Ok()`, `Data.Ok(value)`, `Data.FromError(error)`

**Key subtypes**:
- `Data<T>` — generic typed wrapper, `Value` returns `T`
- `DynamicData` — computed on each access via `Func<object?>` (lazy variables like `%!goal%`)
- `DataList<T>` — typed list that extends Data, carries error state

**Relay, don't repackage**: Intermediate layers pass Data as-is. Never extract `.Value` and rewrap it — that loses Type, Properties, and metadata. Use `Merge()` to combine results.

**Navigation**: Data supports dot-path traversal — `data.GetChild("user.address[0].city")` navigates nested structures uniformly across dictionaries, CLR objects, JSON, and lists.

---

## Actors

Three actors represent execution identities with isolated resources:

```
app._shutdownCts (infrastructure root)
  |
  System (linked to App shutdown)
    |--- User (linked to System)
    |--- Service (linked to System)
```

| Actor | Level | Purpose |
|-------|-------|---------|
| **System** | 2 | Root of cancellation hierarchy. Runs bootstrap (`system/.build/run.pr`). Persistent settings store. |
| **User** | 1 | End-user operations. Default actor. |
| **Service** | 1 | External service operations. |

Each actor owns:
- **Context** — request-level execution state
- **Channels** — isolated I/O streams
- **SettingsStore** — persistent key-value storage (SQLite, per-actor)
- **CancellationToken** — linked to parent for cascading cancellation
- **Identity** — cryptographic identity

### Cancellation hierarchy

Cancel **User** -> only user context stops, System and Service keep running.
Cancel **System** -> cascades to User and Service (everything stops).
`app.RequestShutdown()` -> cancels the root, cascades through everything.

Per-action timeouts layer on top via a push/pop stack on Context — the `timeout.after` modifier creates a linked CancellationTokenSource for the wrapped action's duration without affecting the actor token.

---

## Context

Request-level state for a single execution. Created per actor, carries everything an execution needs.

```
Context
  .Id                   unique execution identifier
  .App                  back-reference to App
  .Actor                owning actor
  .Variables            %variable% storage (thread-safe)
  .CallStack            optional frame tracking
  .Goal                 currently executing goal
  .Step                 currently executing step
  .CancellationToken    from actor (with timeout stack on top)
  .Parent               for nested execution (child contexts)
  .ConfigScope          goal-scoped settings
  .Setup                during setup execution (run-once semantics)
  .Test                 test context when --test flag active
  .Event                the event whose call is running (`%!event%`)
  .Trace                per-execution diagnostic identity (see trace.md)
```

`Trace` — created in the Context constructor and carried for the lifetime of the execution. Sub-goal calls share the parent's Trace; forking a new Context creates a new one. Used by builder pipeline + LLM debug to correlate diagnostic files. See [trace.md](trace.md).

### Context variables (lazy)

All prefixed with `!`. Two live in the context's memory, resolved on access via `DynamicData`: `%!app%` and
`%!context%`. The place in play is the system's shortcuts (`/system/shortcut/*.goal`, each a goal returning its
asker's place): `%!goal%`, `%!step%`, `%!error%`, `%!test%`, `%!channel%`. Any other `%!x%` is the app's member
(`%!callStack%`, `%!event%`, `%!trace%`, …).

With nothing in play (no error, event or test current) the name is unset: a question (`if`, `assert`) reads null, a use is `VariableNotFound`, and a text keeps the `%!x%` as written. A node's `current` answers an uninitialized Data (`type/node/current/this.cs`), and a shortcut whose goal returns what isn't set is unset too (`shortcut/this.cs`); a goal that fails is that failure. `%!goal%` read from C# with no goal running is a null, not unset.

### Child contexts

`context.Child(runner, token)` (`actor/context/this.cs:71`) — the context a task runs in: its own calls, whose first frame keeps every write the task makes and reads through to the parent context's frames and memory, live; its own cancellation; its settings chained to the parent's. The app is the same.

---

## Execution Flow

### Bootstrap

```
app.Start()
  -> CurrentActor = System
  -> reads system/.build/run.pr via GoalCall
  -> RunSteps(goal.Steps, context)
```

After bootstrap, PLang code drives everything. The C# runtime is just the dispatcher.

### The execution loop

```
RunSteps(steps, context)
  for each step:
    for each action in step.Actions:
      Run(action, context)
        -> Modules.GetCodeGenerated(action)
        -> handler.ExecuteAsync(action, context)
        -> result stored as %!data% on context.Variables
    
    sub-step control:
      condition.if sets step.Disabled on indented children
        -> disabled steps are skipped by the runner
```

### Dispatch kernel

```csharp
Run(action, context)
  var executor = Modules.GetCodeGenerated(action.Module, action.ActionName, context);
  var result = await executor.ExecuteAsync(action, this, context);
  
  // Result stored as %!data% — available to the next action or variable.set
  result.Name = "!data";
  context.Variables.Put(result);
  
  return result;
```

### Goal resolution (GoalCall)

1. If `PrPath` is set -> file.read directly
2. Walk up the step's goal chain (sub-goals)
3. Check `app.Goals` (in-memory cache)
4. Derive PrPath: `.build/{name}.pr`
5. Try relative to calling goal's folder
6. Try root-relative

---

## Goal / Step / Action Hierarchy

```
Goal
  .Name, .Description
  .Steps          Steps collection (owns the loop)
  .Goals          sub-goals (nested)
  .Path / .PrPath file locations
  .Visibility     Public or Private
  .Parent         back-reference

Step
  .Text           the PLang instruction
  .Actions        Actions collection
  .Index          position in goal
  .Indent         sub-step nesting level
  .Goal           back-reference

Action
  .Module         "file", "variable", "http", etc.
  .ActionName     "read", "set", "request", etc.
  .Parameters     List<Data> (named inputs)
  .Modifiers      Modifiers collection — per-action wrappers (cache/timeout/error)
  .Step           back-reference
```

Navigation reads naturally: `goal.Steps[0].Actions[0].Module` — "goal's first step's first action's module."

Collections own their loops (OBP rule 5). Steps iterates its own steps, Actions runs its own actions. Parents delegate, never iterate children directly.

---

## Modules (Action Registry)

Flat `module.action` registry. No hierarchy, no inheritance.

The catalog rendered for the LLM builder is derived from these registered handlers via `app.Module.Describe()` plus `app.module.builder.Types.@this.Build()`. Describe() reads class shape from C# attributes (`[Action]`, `[Modifier]`, `[Default]`, `[Code]`) and per-action prose (Description / Notes / Examples) from markdown files at `os/system/modules/<module>/{module,<action>}.{description,notes,examples}.md` via `MarkdownTeaching.Load(...)`. Per-action Notes/Examples render in the **user message** of the writer's `llm.query` (the Properties stage) only for the actions the decider listed for a step — the cross-cutting system prompt (`Properties.llm`) carries only the kernel (formal grammar + rules). See [catalog.md](../../os/system/modules/catalog.md) for the full attribute + markdown contract. Variable-name slots are typed via `Data<app.variable.Variable>` (no attribute) and render as a variable name based on the wrapped type.

### Discovery

Scans assemblies for types with `[Action]` attribute implementing `ICodeGenerated`. Extracts module from namespace: `app.module.{module}.{actionName}`.

### Handler pattern

```
Record (parameters):  lowercase action name     -> set, save, read
Handler (execution):  PascalCase + Handler      -> SetHandler, SaveHandler
Namespace:            app.module.{module}       -> module.variable
Registry key:         {module}.{record}         -> variable.set
```

The source generator emits a partial-class extension on the action handler itself. `Resolve(action, context)` works each parameter out once as a `Data<T>` (a `%var%` inside it is read at `Value()`) and makes the handler through one private constructor that takes every parameter; the catalog keeps one `Resolver` handler per class (`goal/step/action/this.cs:405`) to call `Resolve` on. It wires capability interfaces (`IContext`, `IChannel`, `IStep`), eagerly resolves `[Code]`s, and emits `__SnapshotParams` for error reporting. No separate `*__Generated` records — the action record IS the partial class.

A parameter the step does not give falls to the settings, then to the frozen default, then to `[Default]` (`PLang.Generators/Emission/Property/Data/this.cs:171-182`). The settings answer through `actor.setting.Get(action, option)` (`actor/setting/this.cs:109`): this run's value at the action's address, then the module's, the closest scope first; else the saved rows, the action's before the module's. The scope that answers keeps the answer by (module, action, option) at the store's version, so the same ask is one dictionary read while nothing is set, saved or removed anywhere in the chain (`:111-122`). A scope with no value or rows of its own (a goal call's) reads through to its parent's kept answer (`:144`).

### Source-generator OBP shape

`PLang.Generators/` mirrors the per-folder `@this` convention:

```
PLang.Generators/this.cs                — IIncrementalGenerator entry point
  ├ Discovery/this.cs                   — Roslyn predicate + GetActionClassInfo + property factory
  └ Emission/
      ├ Action/this.cs                  — per-handler emitter (partial-class shell, ExecuteAsync, __SnapshotParams)
      └ Property/
          ├ this.cs                     — abstract base (EmitProperty, EmitSnapshotEntry)
          ├ Data/this.cs                — Data<T> / plain Data emission (incl. Data<Variable> name-slots)
          └ Code/this.cs                — [Code]-attributed emission
```

`Discovery.GetActionClassInfo` builds an `ActionClassInfo` record (with `EquatableArray<T>` collections for incremental-cache stability — see [`good_to_know.md`](good_to_know.md)). `Emission/Action` consumes that record and dispatches per-property to the right `Emission/Property/*` leaf via the polymorphic `ActionProperty` base.

### Property kinds (PLNG001 build-time gate)

Action property positions are constrained at build time. `Discovery.IsValidActionProperty` accepts only:

| Shape | Resolution | Used for |
|-------|------------|----------|
| `Data<T>` | `Action.GetParameter(name).As<T>(Context)` lazily on read | Standard handler param |
| `Data` (plain) | Same as `Data<object>` | Untyped passthrough |
| `[Code] T` | Eager `app.Code.Get<T>()` in `ExecuteAsync` | Pluggable infrastructure (HTTP, signing, LLM) |

Any other shape (raw `partial string`, `partial int`, untagged primitives, attributed strings) reports the **PLNG001** error: *Property '{0}' on action '{1}' must be Data<T> or [Code]. Raw scalars are not permitted.* The diagnostic carries the full identifier span so IDE squiggles underline the property name.

For parameters that name a variable rather than carry its value — write targets and read-by-name lookups (`variable.set`, every `list.*`, `loop.foreach` ItemName/KeyName) — use `Data<app.variable.Variable>`. `Variable` implements `IRawNameResolvable`, a marker that tells `Data.AsT_Impl` to skip the `%var%` substitution branch and dispatch to `Variable.Resolve(raw, ctx)` directly. Both `value="%x%"` and bare `value="x"` collapse to `Variable { Name = "x" }`, so the name-slot semantic survives whichever shape the LLM emits — including the case where `x` doesn't yet exist (`set %x% = 5` creating x for the first time). Use sites read `Foo.Value`; Variable's implicit `string` operator and `ToString() => Name` cover the read paths. Discovery detects `T : IRawNameResolvable` on non-nullable `Data<T>` slots and the Action emitter emits a pre-`Run()` guard mirroring `[IsNotNull]` — a missing slot surfaces as `MissingRequiredProperty` ServiceError before the implicit conversion can NRE. See [`data-generic-design.md`](data-generic-design.md) and [`good_to_know.md`](good_to_know.md) for the resolution and gotcha details.

### Key interface

```csharp
public interface ICodeGenerated
{
    Task<Data> ExecuteAsync(Action action, Context context);
    List<ParamSnapshot> SnapshotParams() => new();    // default-impl; generator overrides per handler
}
```

All handlers register through this. The generator adds it automatically — handlers never write `: ICodeGenerated` themselves.

`SnapshotParams()` is stamped onto `Error.Params` by `App.Run` on failure (see *App.Run dispatch* in [`good_to_know.md`](good_to_know.md)) so the resulting error carries "param X arrived as Y" without re-running.

---

## Action Modifiers

Modifiers wrap a single action with cross-cutting behavior — caching, timeouts, error handling — without touching the action's own logic. They are regular actions whose handlers implement `IModifier` and carry a `[Modifier(Order = N)]` attribute.

### Shape

A modifier is an action that appears in an action's `Modifiers` collection (not in the step's `Actions` list) in the `.pr` file. At build time, modifier actions are grouped onto the preceding executable action and sorted by `Order`.

```
Step
  Actions: [
    Action("file", "read") {
      Modifiers: [
        Action("timeout", "after") { Ms = 1000 },   // Order = 1 (outermost)
        Action("cache",   "wrap")  { DurationMs = 60000 }, // Order = 2
        Action("error",   "handle") { RetryCount = 3 }     // Order = 3 (innermost)
      ]
    }
  ]
```

### Runtime: right-to-left fold

`Action.RunAsync` builds an innermost dispatch delegate and asks its `Modifiers` collection to fold the list around it:

```csharp
Func<Task<Data>> dispatch = () => context.App!.Run(this, context);
var result = await Modifiers.RunAsync(dispatch, context);
```

`Modifiers.RunAsync` walks the list right-to-left. Each action resolves its own handler via `Action.WrapAround`, which populates the source-generated parameters and returns the wrapped delegate. First in the list = outermost wrapper.

### IModifier

One contract:

```csharp
public interface IModifier
{
    Func<Task<Data>> Wrap(Func<Task<Data>> next, Context context);
}
```

- `cache.wrap` (Order = 2) — check the cache before `next`; store the result after if it succeeded.
- `timeout.after` (Order = 1) — cap `next` with a CTS on the context's cancellation stack.
- `error.handle` (Order = 3) — await `next`; on failure, match filters → retry → call error goal → ignore.

### Builder grouping

The LLM returns a flat action list. `Actions.GroupModifiers(modules)` walks that list and attaches every modifier action (any action whose handler carries `[Modifier]`) to the nearest preceding executable action. Inside each action, modifiers are sorted by `Order` so runtime gets a pre-ordered fold input. A leading modifier with no preceding executable is dropped and recorded as a `DroppedLeadingModifier` warning on the step.

### Adding a modifier

1. Write a handler class with `[Modifier(Order = N)]` and implement `IModifier.Wrap`.
2. Give it an `[Action(...)]` name so it registers through normal module discovery.

No Step changes, no runtime changes, no prompt changes — the new modifier appears in the action registry and the LLM can pick it like any other action.

---

## The step cache's key

`on.cache` (`module/on/cache.cs`) keeps a success under `step:key:<name>` when the step names a key, else under `step:goal:<fingerprint>`, so a named key never reads another step's own entry. A named key is the whole key, shared by every actor and step that names it.

The fingerprint (`goal/step/action/this.Fingerprint.cs`) is the actor's name, the goal's address, the step, the action's place in it, its module and name, and a sha256 of what it runs with. For each option every source that may answer it goes in (what C# gave, what the step wrote, the settings, what the build froze), so whichever wins is covered. The values are never in the key, only the digest, written as it goes (`crypto/type/hash/digest/this.cs`).

The rule for what goes in: **what a step can read of what it is handed can change its answer, so it is in the key.** A value is added whole (type, content, properties, who signed it, what it came from); a file is what it holds, its bytes and where it is; text with variables is the text as written plus what each variable holds, with nothing rendered; an option naming a variable adds what the variable holds, when the action is cacheable; a held action adds what it would run with. A url counts as a file does, by what it holds, so it is fetched once for each reference, also on a hit: by its address alone a changed page would answer as before. A value with no written form is `CacheKeyNeeded`.

Left out: a signature's nonce, times, hash and `!signature.expired` (new at every signing, or the clock), the signer's name, how the run that made a value went on (`!handled`, `!returned`), plang's bookkeeping, and the dates a disk would answer. A goal that reads the outside (a disk, a table, the clock) or a variable it isn't passed is not seen by the key.

Every different value keeps its own entry until it expires, and nothing bounds the cache's size. The whole value is read and hashed at each attempt, hit or miss.

A new fact a step can read of a value goes into `Fingerprint` with it, pinned in `CacheWrapTests` by a step read from `.pr` text, as the loader reads one.

---

## Events

Lifecycle hooks at every level: Goal, Step, Action.

### Event types

```
BeforeGoal / AfterGoal
BeforeStep / AfterStep
BeforeAction / AfterAction
OnError
OnBeforeGoalLoad / OnAfterGoalLoad
OnBeforeStepLoad / OnAfterStepLoad
OnCacheHit / OnCacheMiss
```

### Execution flow

```
goal: before events
  step: before events
    action: before events
    action
    action: after events
  step: after events
goal: after events
```

A bound call runs a goal, so an event handler is PLang code in the execution flow. Each side runs the actor's list for the item in bind order. An actor's events are lazy: the first ask loads them, and an item's list is made on its first ask (`events.md`).

An event does not run inside its own run in a flow: `context.Enter(event)` answers null when it already runs there (`actor/context/this.cs:279–292`).

---

## Channels

Named I/O streams for reading and writing data.

```
app.channels        app-level channel registry
Actor.Channels      per-actor channel collection
```

Standard channels: `default`, `stdin`, `stdout`, `stderr`.

Each channel has a Stream, Direction (Input/Output/Bidirectional), and a `Mime` (the wire content type — `text/plain` by default; per-channel override).

### Serializers

Routes MIME type to serializer (each `ISerializer` declares `Type` and `Extension`):
- `application/json` (`Json`) — JSON view of `data.Value`, laid out as `%!app.type.kind.json.setting.layout%` says (`formatted`, the default, or `compact`), every character as itself
- `application/x-ndjson` (the `jsonl` kind) — one compact json record per line, a list one line per element
- `text/plain` (`Text`) — `data.Value.ToString()`
- `application/plang` (the single PLang wire serializer) — full Data shape `{name, type, value, properties, signature}`, composed over `Json` with `Wire` + `Transport.ForOutbound` + `Sensitive.Strip` modifiers (`Wire` was named `WireJsonConverter` before `data-normalize`)

`Channels.ReadAsync<T>(path)` reads a file, determines MIME from extension, deserializes via the matching serializer. The registry's lookup APIs are `GetByType(mime)` / `GetByMimeType(mime)` (throws when unregistered) and `GetByExtension(ext)`.

---

## Variables

Thread-safe storage for `%variableName%` resolution.

```csharp
Variables.Set(data)              // store Data under data.Name
Variables.Set("name", value)     // wrap raw value in Data and store
Variables.Get("name")            // retrieve Data
```

On replacement of an existing Data binding, event subscribers (`OnCreate`/`OnChange`/`OnDelete`) are aliased onto the new Data — they follow the *name* across re-binding so debug watches see every assignment. `Properties` stay attached to the Data instance — they're result metadata, not binding metadata. `variable.set` is the sole binding-mint site for user-visible variables; see [`variables.md`](variables.md) and [`data-generic-design.md`](data-generic-design.md) for the full identity contract.

### Dot-path resolution

```csharp
Variables.Set("obj.property[0].nested", value)
```

Extracts root name, navigates via `GetChild()`, sets the value at the leaf. Works across dictionaries, CLR objects, and lists.

### System variables (auto-registered)

`%Now%`, `%NowUtc%`, `%GUID%` — lazy, computed on access.

---

## Config

Goal-scoped module configuration with scope chain resolution.

```
context.ConfigScope -> parent.ConfigScope -> ... -> app.Config.Defaults -> class default
```

Modules define `IConfig` types. The source generator wires `app.Config.For<T>(context)` to create a `ModuleView<T>` — a context-bound view that resolves each property through the scope chain.

---

## CallStack

Optional frame tracking for debugging and error reporting.

```csharp
CallStack.Push(action)              // create CallFrame, check MaxDepth (1000)
CallStack.PopAsync()                // remove frame
CallStack.PushError(action, error)  // create frame on error (even when disabled)
CallStack.Errors                    // all errors that occurred (collection, not proxy)
```

Each `CallFrame` captures: Action (navigate trace on demand: `action.Step.Goal.Parent...`), Parent frame, Variables snapshot, Errors, Phase, timing.

Can be disabled for performance (`IsEnabled = false`). When disabled, zero overhead on happy path — error frames are created on demand via `PushError()`.

`%!error%` is not a context variable — it's passed as a parameter to the error goal via the `error.handle` modifier's `Goal.Parameters`.

---

## Error Handling

An error is an `Error` — the one error type — and carries rich context:

```
Error
  .Message, .Key, .StatusCode
  .Step, .Goal              execution location
  .call                     the call the error happened in; its callers are .call.list
  .Variables                each variable's Data at the time of error (assert; every error under --debug)
  .FixSuggestion, .HelpfulLinks
```

Error hierarchy: `Error` -> `ActionError`, `StepError`, `GoalError`, `ServiceError`, `ValidationError`, etc.

An error is shown by plang: `/system/error/Show` renders the template for its status code
(`os/system/error/400.txt` short, `500.txt` full) and writes it to the error channel. A failed top-level
run is shown once by `App.Start`; the process prints `[Key] Message` only when that show itself failed.

**Convention**: Match error mechanism to return type.
- `Data` / `Data?` return -> `Data.FromError()`
- Constructor / void -> throw
- `string` / `Type?` -> null

Error handling is a per-action **modifier** (`error.handle`), written as `on error ...` in the step text. Each modifier carries its own match filters (StatusCode/Key/Message), retry count, retry budget, error-goal call, and ignore flag. Multiple actions in the same step can have independent handlers.

When an error goal is called, the error is passed as `%!error%` parameter to the goal call — it flows in as data, not as context state. After the error goal returns, `%!error%` is scoped to that goal's variables.

---

## Snapshot / Restore

What round-trips across a suspend is what is tagged `[Snapshot]`: the app is written in the snapshot view (`View.Snapshot`), each object writing its own tagged members, and read back onto the app the run goes on in, each object reading itself. See `snapshots.md`. A value that something finds (an actor, the app, an event, a goal) is written as what finds it, so references across objects are by name, never by pointer. `app.Snapshot(context)` takes the app once and signs it; a resume reads the bytes back onto a sub app.

What nothing tags (modules, goals, channels, the cache, the filesystem) is made again from the app's own files when an app is born. There's no third bucket and no per-call opt-in.

See `snapshots.md` for what takes part, the call stack's frames and the resume.

---

## Callbacks

A callback is a signed snapshot (`snapshots.md`): where this run was paused and how to land back there. A pending `output.ask` carries one (`module/output/ask.cs`), and an error's `%!error.callback%` holds the run as it stood where the error happened (`error/this.cs:150`).

The public verb is `- start %callback%` (`callback.start`, `module/callback/start.cs`). It goes on through the one resume door, `snapshot.resume`, so a callback is checked as every resume is: unsigned (`SnapshotUnsigned`), past its end (`Expired`) or another app's (`SnapshotNotTheApps`), it is refused before anything is restored; one changed since it was signed never gets past its read.

A pending ask resumes by pre-binding the answer under the sentinel `%!ask.answer%` and re-running the goal, so the second call to `output.ask` answers with it. An error's callback goes on from where the error happened, in a sub app.

The wire serializer is `application/plang` — a single, merged serializer composed over `Json` with `Wire` + `Transport.ForOutbound` + `Sensitive.Strip` modifiers (the historical `application/plang+data` variant was merged on `data-serialize-cleanup`; the `Wire` class itself was named `WireJsonConverter` before `data-normalize`). Signing is **converter-driven**: `Wire.Write` fires `data.EnsureSigned()` sign-if-missing on every Data it walks, so any Data egressing through any channel auto-seals. Forwarding preserves provenance — Alice's inner signature rides intact under Bob's outer signature.

See `callbacks.md` for the full design.

---

## Directory Structure

```
app/
  this.cs                     app runtime root
  GlobalUsings.cs             type aliases
  
  actor/
    this.cs                   Actor (System/Service/User)
    context/
      this.cs                 request-level context
  
  data/
    this.cs                   universal Data type
    this.Result.cs            error/success concern
    this.Navigation.cs        dot-path traversal
    this.Transport.cs         compress/wrap/encrypt (the transport pipeline)
    Properties.cs             IDictionary<string,object?> sidecar metadata
    Wire.cs                   five-field wire shape + sign-if-missing (renamed from WireJsonConverter on data-normalize)
    this.Normalize.cs         walks Value into uniform primitive | byte[] | Data | List<>
    this.Reconstruct.cs       reverse walker — Reconstruct<T> + FromNormalized hooks
    Navigators/               per-type navigation
  
  goals/
    this.cs                   goal collection
    goal/
      this.cs                 goal entity
      GoalCall.cs             goal resolution
      steps/
        this.cs               steps collection
        step/
          this.cs             step entity
          actions/
            this.cs           actions collection
            action/
              this.cs         action entity
    setup/
      this.cs                 run-once setup system
  
  event/
    this.cs                   an event: its item's moment, its side, what it runs
    call/ clause/ code/       the kinds: a goal call, an action's clause, C#
    inherited/                a maker's event a sub app took in
    list/                     an actor's events (actor.event), loaded on the first ask
    on/                       an item's moments, their before and after sides
    setting/                  event.setting.goal, event.setting.system
  
  channels/
    this.cs                   channel registry
    channel/                  named I/O stream
    serializers/              content-type routing
  
  modules/
    this.cs                   action registry & dispatcher
  
  modules/
    ICodeGenerated.cs         handler interface
    IContext.cs               context injection
    IChannel.cs               channel injection
    goal/call.cs              goal call action
    variable/                 variable operations
    file/                     file operations
    condition/                condition operations
    http/                     HTTP operations
    build/                    build-time goal parsing & persistence
    cache/                    step result cache
    callback/                 callback resume
    code/                     pluggable code registry
    debug/                    debug output
    settings/                 persistent key-value storage
    ...                       20+ more modules
  
  variables/                  %variable% storage
  config/                     goal-scoped settings
  callstack/                  frame tracking
  types/                      type knowledge system
  errors/                     error hierarchy
  filesystem/                 sandboxed I/O
```

---

## OBP Design Principles (Summary)

1. **Behavior belongs to the owner** — whose data does this method touch? That's the owner.
2. **Navigate, don't pass** — reach dependencies through the object graph, never decompose into parameters.
3. **Names describe what the object IS** — nouns for properties, verbs for methods.
4. **Keep object references, not extracted fields** — store `Step`, not `step.Text`.
5. **Collections are the API** — expose the collection, don't proxy it. Parents delegate, never iterate children directly.
6. **Request state is a parameter, never stored** — if per-request, pass it. If per-object, store it.
7. **Data flows — relay, don't repackage** — never extract `.Value` and rewrap. Relay the Data.
8. **No redundant wrappers** — if the data already exists on an object, pass that object.

**The fix progression**: Create the type -> move behavior to owner -> store root, navigate internally -> pass the caller as a whole. Each step feels done but may still violate OBP at the next level.

See [object_pattern_formal.md](object_pattern_formal.md) for the full OBP specification with examples.
