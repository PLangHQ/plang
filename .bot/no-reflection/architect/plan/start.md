# no-reflection

What an action's options are is written into the action by the source generator when plang is built. No app finds it out with .NET reflection while it runs.

**Status:** planned 2026-12-29 on runtime2 5d970927a. Ingi: "Using reflection???", and "Yes" to a small branch. The lighter way: tests first, one review at the end, two hours. Security isn't needed, unless the cache key (below) turns out to change.

## Why

```plang
- call Report
```

Before the action starts, plang checks the step against the action's own list of options, twice (`PLang/app/goal/step/action/this.cs`):

1. `:439`: does the step name an option the action doesn't have? Then the `.pr` is old.
2. `:479`: is a variable that an option reads missing?

The first ask makes that list, in each root app, with reflection: `Reflect` in `PLang/app/type/property/list/this.cs:63` walks the class, and the constructor in `PLang/app/type/property/this.cs:21` asks .NET for each option's `?`, default and marks. It makes all the options, also those the step doesn't use. `goal.call.Allow` alone costs about 18 KB (the codeanalyzer, 2026-12-29).

The generator reads the same facts from the same class when plang is built, uses them in `Resolve`, and doesn't write them down. So one fact is worked out twice.

## What the developer sees

Nothing changes. No step, teaching or prompt reads differently, so there is no plang test. The goldens say so.

## How it works

**The generator writes the description.** Each generated action gets one new member beside `Resolve`, named for what it answers, as the catalog names it:

```csharp
// NEW on ICodeGenerated; the default, for a handler written by hand, is none
IReadOnlyList<property.@this> Property(type.list.@this types) => [];

// NEW, generated into goal.call. The rows are made the way property/list/this.cs:94 makes `channel` today
new Property { Name = "Allow", Type = …, Nullable = true },
```

**Who asks.** The action's own list, at its first read, as today (`Rows`). It asks the action's kept handler (`Resolver`, `goal/step/action/this.cs:444`) instead of reflecting the class. A run makes that handler a moment later anyway. Nothing is prepared at start.

**The type, only when somebody asks for it.** An option's type (`list<text>`) is found in the type list, which names a C# class with reflection of its own. That stays, since a class's plang name has one owner. But a run needs it only for an option the step wrote. So the option looks its type up at the first ask, and check 2 asks the step's options before it asks what type they are.

**What the generator has to learn.** It knows the name, the C# type, `?`, `[Default]` and a type's own default. New: `[Input]`, `[Implied]`, `[Binds]`, `[Records]`, whether it takes a moment, and the `channel` row of an `IChannel` action.

**Two other places read an option through its C# member** (`Member`):

| Place | What holds after |
|---|---|
| `goal/step/action/formal/reader.cs:398`, `[Records]` | the option says it itself, as it says `IsImplied` |
| `goal/step/action/this.Fingerprint.cs:27`, the value C# gave an action it put together, for its cache key | the key covers each option's real value. `SnapshotParams` can't be used: it answers `******` for a sensitive one, so two different secrets would give one key |

## What the locked core gets

| Change | Ingi |
|---|---|
| `ICodeGenerated` gets one member | yes, 2026-12-29 |
| `property`'s constructor from a `PropertyInfo` goes | yes, 2026-12-29: shown to him as what goes |
| `property` says two facts a generated row has to set and only that constructor could: that its elements are records (`[Records]`, read through `Member` today), and that it takes a moment (`_isMoment`, private today) | **open, asked 2026-12-29.** Not built before his yes |

The surface golden is re-pinned with this table as its reason. Anything more comes to the architect first.

## What goes

- `Reflect` and `_capabilityInterfaces` in `type/property/list/this.cs`.
- The constructor from a `PropertyInfo` in `type/property/this.cs`. Nobody else uses it.
- The filter that drops an option typed `clr`, if the count finds none.
- `Member` on an option. A type's own members still have it, since they are read through it.

## Tests

All C#, seen red first where the row says so.

| # | Test | Expected |
|---|---|---|
| 1 | every action's options, compared with the class itself: the test reflects, production doesn't | the same names in the same order, `?`, defaults and marks. Stays, so a mark the generator doesn't know is found |
| 2 | the pages and the decider's goldens (`ModulePageTests`, `TypePageTests`, `PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests`) and formal's | not one byte moves |
| 3 | `call Report` run in a new root app | `Allow`'s type isn't looked up. Red today |
| 4 | an old `.pr` with an option the action no longer has | "rebuild the goal", as today |
| 5 | a missing variable in an option | the step stops, naming it, as today |
| 6 | the cache key of an action C# put together, with two different values in a `[Sensitive]` option | two different keys, as today |
| 7 | an action from a DLL loaded with `module.add` | its options are there |
| 8 | many apps asking one action's options at once | each option once |
| 9 | the bytes of a root app's first `goal.call` | a byte pin between today's and the new number |

## Measured before the review

| What | Must be |
|---|---|
| a root request's bytes | down. By how much is written here when the codeanalyzer has split up the 18 KB |
| the cold start of the CLI and of a root app (`Tools/Bench`, `cold`) | not up. In October a table for all the types made at build cost 39 to 43 ms of JIT. This one is made only for the actions an app runs, but it is measured early, before the rest is finished. If it's up, stop and tell the architect |

## Not in this branch

- The type list's own tables (held; Ingi, October: "maybe wait with tables").
- Finding the actions in an assembly (`[Action]`, `module/this.cs:184`) and making the class (`:355`): a DLL's actions can only be found that way.
- The other reflection in production, some 200 lines. It goes in the backlog, to be gone through on its own.

`option-read`, on planghost, changes the same part of the generator. Whichever is merged second takes the other in.

## The patterns it follows

| Pattern (`Documentation/v0.2/obp-patterns.md`) | Here |
|---|---|
| a birth fact, not a search | an option's facts are written where the class is written |
| the first asker loads it | the list at its first read, a type at its first ask |
| one question, one answer, on the element | what options an action has is answered by the action |
