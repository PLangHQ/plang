# no-reflection: coder

**Version:** v1. The plan is `../architect/plan/start.md`, the decisions are in `../architect/summary.md`.

## What this is

Before an action runs, plang checks the step against the action's list of options: is there an option the action doesn't have, and is a variable missing? Each root app made that list with .NET reflection, though the source generator had read the same class when plang was built. Now the generator writes the options into the action's class, and no app works them out while it runs.

## What was done

- **The class says its options.** `ICodeGenerated.Property` answers a new list, which the generator writes (`EmitRows` in `PLang.Generators/Emission/Action/this.cs`, `EmitRow` in `Emission/Property/Data/this.cs`). A handler written by hand has none.
- **The module's action asks its class** the first time somebody needs the options, and keeps one list (`PLang/app/goal/step/action/this.cs`). Only an action that holds its `Class` asks; a step's or a composed action holds what is written in it (decision 16).
- **An option says `Records` itself**, and is known to take a moment by its type.
- **Gone:** the reflection in `type/property/list/this.cs`, `property`'s constructor from a `PropertyInfo`, `Member` on an option, and the rule that left out an option typed `clr` (decision 20; plang's own actions have none).
- **A setting's rows** (`type/item/setting/this.cs`) used that constructor too. They take their type from the type list now, and don't say whether the option may be null; nothing reads that.
- **A race, older than the branch:** two apps asking for an action's notes at once each made one, and the builder read the lines of one nobody had opened. An action keeps one `Note` now (decision 19).
- **From the review:** a catalog action makes its runnable from the class it holds, not by its name (decision 21). The generator asks for a mark in one place and reads `[Default]` once, in the invariant culture.
- **Left, by the plan:** `Fingerprint` reads one property of the seed's class with reflection.

The surface golden moved by the plan's three lines and no other (42bb4342d).

## Code example

```csharp
// generated into the action's class
global::app.type.property.list.@this global::app.module.ICodeGenerated.Property => new()
    {
        new global::app.type.property.@this { Name = "Name", Type = Context.App.type.list[typeof(goal)] },
        // …
    };

// on the action: only the module's own holds a Class
get => _property ?? Interlocked.CompareExchange(ref _property,
    (Class == null ? null : Resolver?.Property) ?? new(), null) ?? _property;
```

## Numbers

| | Before | After |
|---|---|---|
| `goal.call`'s options, first ask in a root app | 29,184 bytes and up | 9,600 |
| a root request (codeanalyzer) | 3,600 KB | 3,434 KB |
| cold start, root app (codeanalyzer) | 918 ms | 915 ms |
| the whole catalog's options, once in a process (codeanalyzer) | 36 ms | 90 ms, accepted (decision 17) |

## The gate

On 0cde3bb75, once:

- C# 12,071, 2 red:
  - `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the tests run as root
  - `OptionDefaultTests.EveryCatalogDefault_IsTheOneTheClassIsBornWith`: read an option's `Member`, which is gone. It reads the member off the class now, by the architect's yes, and is green
- plang 562: 561 pass, 1 skipped
- live llm: 13 of 13

After the gate only two test files changed, `OptionDefaultTests` and `OptionStopsTests`; both were run and are green. The gate wasn't run again.

## What's left

Nothing in the branch. It's ready to merge.
