# no-reflection

What an action's options are is written into the action by the source generator when plang is built. No app finds it out with .NET reflection while it runs.

**Status, 2026-12-29, 22:30:** built, reviewed and through the gate; waits only for its merge. It went on after `equal-and-empty` and `file-in-text` (Ingi: "the no reflection should continue once the equal entity is merged"), on runtime2 1bfe7885f, to the structure he and the architect listed that morning, and to the measured numbers. The lighter way: tests first, one review at the end, two hours. Security isn't needed, unless the cache key (below) turns out to change.

## Why

```plang
- call Report
```

Before the action starts, plang checks the step against the action's own list of options, twice (`PLang/app/goal/step/action/this.cs`): does the step name an option the action doesn't have (`Judged`; then the `.pr` is old), and is a variable that an option reads missing (`Variable`).

The first ask makes that list, in each root app, with reflection: `Reflect` in `type/property/list/this.cs` walks the class, and the constructor in `type/property/this.cs` asks .NET for each option's `?`, default and marks.

The codeanalyzer's numbers (2026-12-29, a root request):

| What | KB |
|---|---|
| the 18 options a request makes | 101 |
| of that, asking .NET whether each has a `?` (`NullabilityInfoContext`) | 93 |
| `goal.call`'s options alone, in a new app | 33.7 |
| finding what plang calls `list<text>`, the first time | 1.2 |

The generator reads the same facts from the same class when plang is built, uses them in `Resolve`, and doesn't write them down. So one fact is worked out twice.

## What the developer sees

Nothing changes. No step, teaching or prompt reads differently, so there is no plang test. The goldens say so.

## The structure (settled with Ingi, 2026-12-29)

1. **The action's class** (`goal.call`) knows which options it has. It's the only one that says so, and the generator writes that part.
2. **An option** (`property`) says what it is itself: name, type, `?`, default and marks.
3. **The list** (`property.list`) holds options and finds one by name. It knows nothing about modules or classes.
4. **The module's action** (`call` in `goal`) asks its class for the options the first time somebody needs them, and keeps them.
5. **The step's action** (`call Report`) holds only what the step wrote.
6. **The module** finds an action by name and does nothing with options.

```csharp
// NEW on ICodeGenerated; a handler written by hand has none
property.list Property => new();

// NEW, generated into goal.call
property.list ICodeGenerated.Property => new()
{
    new Property { Name = "Name",      Type = Context.App.type.list[typeof(goal)] },
    new Property { Name = "Allow",     Type = Context.App.type.list[typeof(list<text>)], Nullable = true },
    new Property { Name = "Parameter", Type = Context.App.type.list[typeof(list)], Nullable = true, Records = true },
    // … Actor and Parallel the same way
};

// on the action (goal/step/action/this.cs), in place of `{ get; init; } = new()`
public property.list Property
{
    // born from its class: the class's options; any other: its own, what is written in it
    get => _property ??= Class == null ? new() : Resolver?.Property ?? new();
    init => _property = value;
}
```

(Type names are shortened. `Resolver` is the kept handler each catalog action has already; a run makes it a moment later anyway. It's kept as `Resolver` itself is, so that many apps asking at once keep one list.)

**The trap.** With a list that loads itself, an action made for a step could answer with the catalog's options, as if the step had written them: wrong, and silent. So the action itself says whether it asks a class. Only the module's action is born holding its `Class` (`Add` in `module/this.cs`, the one place that sets it); a step's, a composed one, and one whose name the module doesn't carry have none, and hold what is written in them. Whoever makes an action has nothing to remember, so `Program` and the composed action's constructor stay as they are. Test 3 walks them all.

**Nothing is prepared.** The list is loaded at its first ask, whoever asks, never at start or when the module takes the action.

**The type** is looked up when the list is made, as today. The plan first had a constructor so that each option could wait with it; that would have saved about 1 KB of 101, so it isn't there.

**A choice's default** is born by the choice's own `Create`, which the generated line calls itself. A type with a default of its own (`IDefault<T>`) is asked the same way. A number's default keeps its C# type (`5L`, not `5`).

**That an option takes a moment** (`on.event`'s) is known from its type's class, inside `IsName`, in place of the field the old constructor set.

**What the generator has to learn.** It knows the name, the C# type, `?`, `[Default]` and a type's own default. New: `[Input]`, `[Implied]` and `[Binds]` (read already, c07295146), `[Records]`, and the `channel` row of an `IChannel` action.

**Two other places read an option through its C# member** (`Member`):

| Place | What holds after |
|---|---|
| `goal/step/action/formal/reader.cs`, `[Records]` | the option says it itself, as it says `IsImplied` |
| `goal/step/action/this.Fingerprint.cs`, the value C# gave an action it put together, for its cache key | the key covers each option's real value, as today. `Fingerprint` asks the seed's class for that one property, with reflection, there only: the one place this branch leaves (backlog). It runs only for an action C# put together that is also cached. `SnapshotParams` can't be used: it answers `******` for a sensitive one, so two different secrets would give one key |

## What the locked core gets

| Change | Ingi |
|---|---|
| `ICodeGenerated` gets one member, `Property` | yes, 2026-12-29 |
| `property`'s constructor from a `PropertyInfo` goes | yes, 2026-12-29: shown to him as what goes |
| `property` gets `Records` | yes, 2026-12-29: "Yes, on the records, I'm okay with this" |

The surface golden is re-pinned with this table as its reason. Anything more comes to the architect first.

## What goes

- `Reflect`, `_capabilityInterfaces`, `Rows`' loading, and the constructor that takes a module and a name, in `type/property/list/this.cs`.
- The constructor from a `PropertyInfo` and the `_isMoment` field, in `type/property/this.cs`.
- The filter that drops an option typed `clr`, if a count finds none. If it finds one, it comes to the architect.
- `Member` on an option. A type's own members still have it, since they are read through it.

## Tests

All C#, seen red first where the row says so. Most are written (4ff391a57, fc11c45b7).

| # | Test | Expected |
|---|---|---|
| 1 | every action's options, compared with the class itself: the test reflects, production doesn't | the same names in the same order, types, `?`, defaults with their C# type, and marks (`IsInput`, `IsImplied`, `Binds`, `Records`, `IsName`). Stays, so a mark the generator doesn't know is found |
| 2 | the pages and the decider's goldens (`ModulePageTests`, `TypePageTests`, `PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests`) and formal's | not one byte moves |
| 3 | **changed.** Every action in the catalog, made for a step (`Program`), and a composed one | no options of its own until the step's are read. Green today: it guards the trap. (The old row 3, that `Allow`'s type isn't looked up, goes with the constructor) |
| 4 | an old `.pr` with an option the action no longer has | "rebuild the goal", as today |
| 5 | a missing variable in an option; an option that takes a name or a moment | the step stops, naming it; the name isn't read as a variable |
| 6 | a cache bound before and after every `http.request`, and C# sends two requests that differ in one option; the same with a `[Sensitive]` option | two different answers, never the first one's for the second |
| 7 | an action from a DLL loaded with `module.add` | its options are there |
| 8 | many apps asking one action's options at once | each option once |
| 9 | the bytes of the first ask of `goal.call`'s options (29,184 when it was written) | a byte pin between that and the new number |

## Measured before the review

| What | Must be |
|---|---|
| a root request's bytes (3,575 KB now) | down by about 90 |
| the cold start of the CLI and of a root app (`Tools/Bench`, `cold`) | not up. In October a table for all the types, made at build, cost 39 to 43 ms of JIT. This one is made only for the actions an app runs, but it is measured early: the coder pushes the first state that works and stops, and the codeanalyzer measures it against runtime2. If it's up, the architect decides before anything more is built |
| a build that lists the whole catalog | not slower outside the noise: every action's handler is made then, where only its class was walked before |

Measured on 049bd2972 (`codeanalyzer/v1/measure.md`): a root request 140 KB less, the cold start the same (576 ms both). The whole catalog takes 54 ms more, once in a process, and that is accepted (decision 17).

## Also here

`file-in-text`'s 20 plang tests move from `test/plan/file-in-text/` to their places in the concept tree, first, in a commit of their own. They should have moved before that branch's gate.

## Not in this branch

- The reflection in `Fingerprint` (above).
- The type list's own tables (held; Ingi, October: "maybe wait with tables").
- Finding the actions in an assembly (`[Action]`) and making the class (`Activator`), in `module/this.cs`: a DLL's actions can only be found that way.
- The other reflection in production, some 200 lines. It goes in the backlog, to be gone through on its own.
- One `on.event` holding `on.cache` never stores (backlog, waiting with cleanup 5).

## The patterns it follows

| Pattern (`Documentation/v0.2/obp-patterns.md`) | Here |
|---|---|
| a birth fact, not a search | an option's facts are written where the class is written |
| the first asker loads it | the list, at its first ask, whoever asks |
| one question, one answer, on the element | what options an action has is answered by the action, not by its list looking up its owner |
