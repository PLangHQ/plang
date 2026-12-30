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

Per-action timeouts layer on top via a push/pop stack on Context — the `on.timeout` clause creates a linked CancellationTokenSource for each attempt of its action without affecting the actor token.

---

## Context

Request-level state for a single execution. Created per actor, carries everything an execution needs.

```
Context
  .Id                   unique execution identifier
  .App                  back-reference to App
  .Actor                owning actor
  .Variables            %variable% storage (thread-safe)
  .call                 the frames running now (`%!call%`)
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

`Trace` — made at its first ask, saying when its Context was made, and carried for the lifetime of the Context. Sub-goal calls share the parent's Trace; a new Context has its own. Used by builder pipeline + LLM debug to correlate diagnostic files. See [trace.md](trace.md).

### Context variables (lazy)

All prefixed with `!`. Two are system variables, a new Data at each read (`type/item/variable/list/system/`): `%!app%` and
`%!context%`. The place in play is the system's shortcuts (`/system/shortcut/*.goal`, each a goal returning its
asker's place): `%!goal%`, `%!step%`, `%!error%`, `%!test%`, `%!channel%`. Any other `%!x%` is the app's member
(`%!call%`, `%!event%`, `%!trace%`, …).

With nothing in play (no error, event or test current) a name of plang's own is there and holds null: a question says it is empty, a text prints nothing, `set %y% = %!error%` sets null. A node's `current` answers a null Data (`type/node/current/this.cs`), and so do a shortcut whose goal answers nothing (`shortcut/this.cs`; a goal that fails is that failure) and an app member that holds nothing. A member of such a null is null (`%!error.message%` with no error, `type/item/variable/code/Variable.cs`). A name plang doesn't know (`%!app.nosuch%`) is never set, and reading it is `VariableNotFound` (`variables.md` "A variable never set").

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

### Running a program

How a goal's steps and actions run is in [execution-flow.md](execution-flow.md).

### Finding a called goal

`app.goal.list.Find` (`goal/list/this.cs`) answers the goal a call names, as seen from the goal it is called from. A name without a leading `/` is the calling goal's folder's: the caller's own chain first (the caller and its children, then each ancestor and its children), then a goal of that name in the folder, held or on disk. A leading `/` is the app root's. A name with `..` is refused (`GoalNameClimbs`), and a name with a wildcard is a pattern of goals. A name no goal answers is `GoalNotFound`, naming the folder it looked in.

### Loading a goal

`app.goal.list.Load` (`goal/list/this.cs`) takes a `.goal` file and answers the goal in its `.pr`. A goal the app holds is answered while its `.pr` has the same size and time as when it was read; else a sub app is answered by its origin's goal where it shares the origin's goals; else the `.pr` is read, one read at a time for each file.

The `.pr` is asked about once: one `Stat` through the permission gate says whether it is there, and its size and time are the goal's stamp. The stamp is from before the bytes, so a file that changes while it is read is read again at the next use. No `.pr` is `GoalNotBuilt`; a refused `Stat` is the load's answer with its own error; one whose question still waits is `PermissionDenied` for the `.pr`, so a caller never takes a success to hold a goal when it holds none.

What is bound before a goal loads runs after the `Stat` and before the read, handed the `.pr`: a failure or a handled answer is the load's answer and nothing is read. A goal that isn't built runs none of it. What is bound after runs on the goal's own `load`, handed the goal. A setup goal is refused here (`SetupGoal`): it runs only through setup.

---

## Goal / Step / Action Hierarchy

```
Goal
  .Name, .Comment the name, and the comment written above it
  .Step           its steps (the list owns the loop)
  .Child          the goals written after it in its file
  .Path / .Pr     its .goal file and its .pr
  .Visibility     Public or Private
  .Parent         back-reference

Step
  .Text           the PLang instruction
  .Comment        the comment written above it
  .Code           its actions
  .Index          its number in the goal
  .Line           where it is written: number and indent
  .Goal           back-reference

Action
  .Module         the module: file, variable, http, …
  .Name           read, set, request, …
  .Property       what the step gave it, each a named property
  .Child          the steps under it, for one that has a body
  .Step           back-reference
  its on moments  its own clauses (on.error, on.cache, on.timeout)
```

Navigation reads naturally: `goal.Step[0].Code[0].Module` — "goal's first step's first action's module."

Collections own their loops (OBP rule 5). A goal's step list runs its steps, a step's code runs its actions. Parents delegate, never iterate children directly.

---

## Modules (Action Registry)

Flat `module.action` registry. No hierarchy, no inheritance.

The registry holds each module and its actions. A module's action (`module[name]`, what the builder's catalog reads) holds its class and answers its options, what it returns, its marks and its prose. The options are the class's own: the source generator writes them into it (`ICodeGenerated.Property`: each option's name, type, `?`, default and marks), so nothing reflects the class for them. The action asks its class at the first need and keeps one list, however many apps ask at once; a step's action holds only what the step wrote. The prose (Description / Notes / Examples) is markdown at `os/system/modules/<module>/{module,<action>}.{description,notes,examples}.md`, read when first asked for. Per-action Notes/Examples render in the **user message** of the writer's `llm.query` (the Properties stage) only for the actions the decider listed for a step — the cross-cutting system prompt (`Properties.llm`) carries only the kernel (formal grammar + rules). See [catalog.md](../../os/system/modules/catalog.md) for the full attribute + markdown contract. An option that names a variable is typed `Data<app.type.item.variable.@this>` (no attribute).

### Discovery

Scans an assembly for classes with `[Action]` that implement `ICodeGenerated`. The module is the namespace segment after `app.module`; the action's name is the one `[Action("name")]` gives, else the class's name in lowercase.

### Handler pattern

```
Class (one per action):  PascalCase, tagged [Action("set")]  -> Set, Save, Read
Namespace:               app.module.{module}                 -> app.module.variable
Named:                   {module}.{action}                   -> variable.set
```

The source generator emits a partial-class extension on the action class itself. `Resolve(action, context)` works each parameter out once as a `Data<T>` (a `%var%` inside it is read at `Value()`) and makes the handler through one private constructor that takes every parameter; the module's action keeps one `Resolver` handler per class (`goal/step/action/this.cs`) to call `Resolve` on. It wires capability interfaces (`IContext`, `IChannel`, `IStep`), resolves `[Code]`s, writes the class's options, and emits `SnapshotParams` for error reporting. No separate `*__Generated` records — the action class IS the partial class.

A parameter the step does not give falls to the settings, then to the frozen default, then to `[Default]` (`PLang.Generators/Emission/Property/Data/this.cs:171-182`). The settings answer through `actor.setting.Get(action, option)` (`actor/setting/this.cs:109`): this run's value at the action's address, then the module's, the closest scope first; else the saved rows, the action's before the module's. The scope that answers keeps the answer by (module, action, option) at the store's version, so the same ask is one dictionary read while nothing is set, saved or removed anywhere in the chain (`:111-122`). A scope with no value or rows of its own (a goal call's) reads through to its parent's kept answer (`:144`).

### Source-generator OBP shape

`PLang.Generators/` mirrors the per-folder `@this` convention:

```
PLang.Generators/this.cs                — IIncrementalGenerator entry point
  ├ Discovery/this.cs                   — Roslyn predicate + GetActionClassInfo + property factory
  └ Emission/
      ├ Action/this.cs                  — per-handler emitter (partial-class shell, options, Resolve, Start, SnapshotParams)
      └ Property/
          ├ this.cs                     — abstract base (EmitProperty, EmitSnapshotEntry)
          ├ Data/this.cs                — Data<T> / plain Data emission and each option's row (incl. variable name slots)
          └ Code/this.cs                — [Code]-attributed emission
```

`Discovery.GetActionClassInfo` builds an `ActionClassInfo` record (with `EquatableArray<T>` collections for incremental-cache stability — see [`good_to_know.md`](good_to_know.md)). `Emission/Action` consumes that record and dispatches per-property to the right `Emission/Property/*` leaf via the polymorphic `ActionProperty` base.

### Property kinds (PLNG001 build-time gate)

Action property positions are constrained at build time. `Discovery.IsValidActionProperty` accepts only:

| Shape | Resolution | Used for |
|-------|------------|----------|
| `Data<T>` | Worked out once by `Resolve`; a `%var%` inside is read at `Value()` | Standard handler param |
| `Data` (plain) | The step's Data as it is, else the frozen default | Untyped passthrough |
| `[Code] T` | Eager `app.Code.Get<T>()` | Pluggable infrastructure (HTTP, signing, LLM) |

Any other shape (raw `partial string`, `partial int`, untagged primitives, attributed strings) reports the **PLNG001** error: *Property '{0}' on action '{1}' must be Data<T> or [Code] T. Raw scalars are not permitted.* The diagnostic carries the full identifier span so IDE squiggles underline the property name.

For parameters that name a variable rather than carry its value — write targets and read-by-name lookups (`variable.set`, every `list.*`, `loop.foreach` ItemName/KeyName) — use `Data<app.type.item.variable.@this>`. The handler reads it with `await Name.Value()` and gets the variable, which writes through `Set(value, context)`; it doesn't have to exist yet (`set %x% = 5` makes it). A required one that the step, the settings and the build all leave out stops the step. See [`good_to_know.md`](good_to_know.md) for the gotchas.

### Key interface

```csharp
public interface ICodeGenerated
{
    Task<(ICodeGenerated? Handler, Error? Error)> Resolve(Action action, Context context);  // this run's handler, its parameters bound
    Task<Error?> Attach(Action? action, Context context);                                    // sets Context, Action, Step, [Code]
    Task<Data> Start();                                                                      // finds what exists only at run, then starts
    property.list Property => new();                                                         // the class's options
    List<ParamSnapshot> SnapshotParams() => new();                                           // what each parameter arrived as
}
```

All handlers register through this. The generator adds it and writes every member — handlers never write `: ICodeGenerated` themselves. The bodies the interface gives are for test handlers written by hand, which have no options.

When an action fails, `SnapshotParams()` is put on `Error.Params`, so the error carries "param X arrived as Y" without re-running.

---

## Clauses

A clause is an action written after the one it belongs to: `on.error`, `on.cache`, `on.timeout`. It sits in the step's code as that action's sibling, is attached to that action's own moments when the program is read (`action/list/this.cs`, `Attach`), and is never started as a step, so it doesn't answer `%!data%`. It runs for every actor running the program. A clause with no action before it is refused when the code is read.

A handler is a clause by implementing `IClause` (`module/IClause.cs`): it answers the event it runs at a moment, and binds it. See [events.md](events.md) for moments and events.

| Clause | Runs on | Does |
|---|---|---|
| `on.timeout` | each attempt: begun before the work, ended after it | gives the attempt a deadline; past it the attempt fails with `Timeout` (408) |
| `on.cache` | each attempt: begun before the work, ended after it | a hit answers in the action's place; a success of the work is stored |
| `on.error` | the failure, after the attempt | retries, recovers or ignores |

One frame spans the action's whole run (`goal/step/action/this.cs`, `Start`): the attempt, then on a failure the action's own `on.error` clauses, then the actor's error events. A retry is another attempt in the same frame, with a fresh deadline and a fresh cache lookup. Several `on.error` clauses are asked in the order written, and the first whose filters match takes the failure.

A cache and a timeout belong to one attempt (`goal/step/action/attempt/this.cs`, internal). Their events only hand them to it (`action.Take`): the actor's before events come first, then the action's own clauses. The attempt then begins them in that order, the first outermost, the action is dispatched, and the attempt ends each one that began, the last one first, whatever happened between. So a check bound before the action runs also when the cache holds the answer, and a held timeout and the action's own both hold. A clause that fails as it begins, or answers in the action's place, is the answer, and those after it never begin. What a clause knows between its begin and its end is on the handler made for that attempt (`attempt.IClause`, `Begin` and `End`). The order written decides about a success that comes too late: `timeout …, cache …` keeps it, `cache …, timeout …` doesn't, and the step answers `Timeout` both ways. An action with no clause makes no attempt object.

An `on.event` step can hold a clause and bind it on actions' moments. A cache or a timeout held this way is one event, before the start: `on.unbind` takes it whole, a sub app takes it in whole, and `%!app.event.list%` shows one row. `When` isn't asked of a clause, since its kind knows which side it runs on. A moment the kind has no side of (`on.error` held on a start) is refused with `ClauseNoEvent`, and so is what no action stands under (a step, a goal).

---

## The step cache's key

`on.cache` (`module/on/cache.cs`) keeps a success under `step:key:<name>` when the step names a key, else under `step:goal:<fingerprint>`, so a named key never reads another step's own entry. A named key is the whole key, shared by every actor and step that names it.

The fingerprint (`goal/step/action/this.Fingerprint.cs`) is the actor's name, the goal's address, the step, the action's place in it, its module and name, and a sha256 of what it runs with. These are those of the action that runs, also when an `on.event` step holds the cache, so two steps that read the same file each have an entry of their own. For each option every source that may answer it goes in (what C# gave, what the step wrote, the settings, what the build froze), so whichever wins is covered. The values are never in the key, only the digest, written as it goes (`crypto/type/hash/digest/this.cs`).

The rule for what goes in: **what a step can read of what it is handed can change its answer, so it is in the key.** A value is added whole (type, content, properties, who signed it and the contracts it was signed for, what it came from); a file is what it holds, its bytes and where it is; text with variables is the text as written plus what each variable holds, with nothing rendered; an option naming a variable adds what the variable holds, when the action is cacheable; a held action adds what it would run with. A url counts as a file does, by what it holds, so it is fetched once for each reference, also on a hit: by its address alone a changed page would answer as before. A value with no written form is `CacheKeyNeeded`.

A step that checks a signature shouldn't be cached: a kept "valid" outlives the signature's expiry. A message that arrives is checked by the read that brings it, before any step, so the cache never stands in for that check.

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

## Calls

A context's calls (`context.call`, `%!call%`, `call/list/this.cs`) are the chain of frames running now: a goal's, a step's, an action's, or one that only binds names (a loop's item, a handler's error). Frames are always pushed; there is no off switch.

```csharp
await using var frame = context.call.Push(action, setting);  // current until disposed
context.call.Current                // the innermost frame
context.call.Error                  // %!error%: the first unrecovered error, from Current outward
context.call.Audit                  // every error this run observed, handled or not
frame.Record(error, context)        // files an error on the frame and in Audit, once
```

A frame (`call/this.cs`) has its `Caller` and `Children`, `Goal`, `Step` and `Action`, its own variables (`Parameter`), `Errors`, `Handled`, `Tags` and `Depth`. Past `MaxDepth` (1500), or with the thread's stack run short, a push is the error `CallStackOverflow`. What costs more is asked for in the call settings (`call/setting/this.cs`): `Timing`, `Diff` (the variables a frame changed) and `History` (frames stay among their caller's children after they end).

`%!error%` is not a context variable, and nothing passes it on: it is the first unrecovered error on the live call chain, read from the frames outward (`call/list/this.cs`, `Error`; `os/system/shortcut/error.goal`).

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

Error handling is a per-action [clause](#clauses) (`on.error`), written as `on error ...` in the step text. Each carries its own filters (Status, Key, Message), retry count and the time the retries are spread over, its recovery actions, their order and an ignore flag. Multiple actions in the same step can have independent handlers.

A recovery runs inside the frame that failed, so it and every goal it calls read that error as `%!error%`. Once the clause recovers or ignores, the frame is marked handled and the error is out of play.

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
