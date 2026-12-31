# no-reflection: the review (head 84c0d9a5d, against runtime2 1bfe7885f)

**Verdict: NEEDS WORK, all small.** The structure is the plan's six owners and holds. One thing changes what a catalog
says (1); the rest are older or small things in files the branch touches.

## Findings

### 1. The `clr` rule went with the reflection (pattern 12, one question one answer: "is this an option?")

`PLang.Generators/Emission/Property/Data/this.cs:44-55`, `Emission/Action/this.cs:192`.

The old `Reflect` left out an option whose type is `clr` ("naming one leaks the C# type, so it is never shown"). The
generated rows are every `Data<T>`. Probed: `app.type.list[typeof(Host)].Name` is `clr`. No built-in action has such an
option, so nothing differs today; an added DLL's action with one now shows `clr` in the catalog and to the builder.
`ActionOptionTests.cs:41` still leaves `clr` out of what it expects, so the test states a rule production no longer has.
The plan says nothing changes. Either the rule comes back, or the architect records that it goes and line 41 goes with it.

### 2. Comments that say what the code doesn't do (all older but one reason: the file was touched)

| File:line | Says | Is |
|---|---|---|
| `goal/step/action/this.Schema.cs:64` | "when `Run` isn't Data-shaped" | the method is `Start` |
| `type/item/setting/this.cs:387` | "one that takes a context gets the asker's; else parameterless" | line 389 always passes the type |
| `Emission/Action/this.cs:14` | "via the object initializer (init auto-props)" | Resolve's private constructor |
| `Emission/Action/this.cs:100` | "held only so `__SnapshotParams` can read" | `Check` (258) and `__Live` read it too |
| `Emission/Action/this.cs:210` | `app.RunAction` | no such thing |
| `Emission/Property/Data/this.cs:8-11` | "object initializer", "field-initializer fallback" | lines 72-74 say there is no initializer |

### 3. The generator asks one question many ways (stray helper, pattern 12)

`PLang.Generators/Discovery/this.cs:157-207`: `prop.GetAttributes().Any(a => a.AttributeClass?.Name == "…")` eight
times, four of them added here. One local `Has("Input")`. `[Default]` is found twice (`:219`, `:236`) and passed on as
two parameters.

`:231` in the same method writes a number default with the build machine's culture (`1.5` → `1,5` on an Icelandic one).
Older; it would fail the build, not run wrong. `CultureInfo.InvariantCulture`.

### 4. A birth fact searched for (pattern 5), older

`goal/step/action/this.cs:437-439`: the action holds `Class` and makes its `Resolver` by its name
(`Module.Create(Name, …)` → `this[name]?.Class`). A name registered again with another class would give the old element
the new class's options. The old `Reflect` looked up by name too. Make it from `Class`.

## Not findings, for the architect

- `ICodeGenerated.Property => new()` serves only hand-written test handlers; production has none (decision 18). The
  plan asks for it.
- `??=` on the docs file handles (`this.Schema.cs:109,124,129`, `module/this.cs:386,392,399`) has the shape of decision
  19. No C# reads one instance and then asks another, so nothing goes wrong today.
- Older and large, for the backlog, not this branch: the formal reader's switches on type names (261, 348-391) and its
  json built from strings (498-545); `IsCondition` by module and action name (`this.cs:143`).

## The second app's birth

No birth asks for options or a handler: after a root app's birth and a sub app's, all 140 catalog actions have neither.

With an event listener on the JIT, a second app's birth compiles the same 10 methods on both trees. With
`DOTNET_TieredCompilation=0`, `cold`'s second birth compiles 16 on both (five runs of six; one base run said 170). So
the 28 to 30 more in `cold`'s count aren't the birth asking for something new. I couldn't name them: `cold`'s count is
the whole process's, and with the listener on they don't appear.

## Mutations (announced, reverted)

| Mutation | Red |
|---|---|
| row 3: the `Class == null` guard removed | 8 of 12 |
| row 1: `IsImplied`, `Records`, `Binds` or `IsInput` left out of the generated row | 1 each |
| `Fingerprint` doesn't read the seed | both `BoundCacheTests` |

## Numbers (row in `Tools/Bench/record.md`, this box)

| | runtime2 | 84c0d9a5d |
|---|---|---|
| root request, KB | 3,600 | 3,434 (lowest on record was 3,597) |
| root birth, KB | 2,150 | 2,090 |
| sub request / sub birth, KB | 209 / 39 | 209 / 39 |
| held after 3,000 requests, MB | 2.1 | 2.0 |
| cold start, root app, 30 runs each, ms | 918 | 915 |

The cold runs were on a busier machine than the first measurement (576 ms both); they compare only with each other.

## Also checked

- Every setting option's type is the one the old constructor gave. A setting row no longer says nullable: `Teaching`
  reads name, type and default only.
- Decision 19's note fix is right. `ActionOptionTests` 13, `BoundCacheTests` 2, `LibraryOptionTests` 1 pass.
- The moved tests: 20 goals and the png are exact renames; `plang --test` over their folders, llm left out: 53 pass,
  0 fail. The full C# sweep and the full plang run are the gate's.

## Pass 1b

fork, middleman, naked collection, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, broken seal,
opened box, clr leak, late stamp, envelope, eager placement, glued name, creative name, verb+noun: no, in what the branch
changed. stray helper: finding 3. second answer: finding 1.
