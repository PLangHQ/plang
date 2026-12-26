# Decision 174 — work done at birth that nobody has asked for

Measured on `schema` at e0f89d5fa. Read and measured only; nothing in PLang changed.

## What was measured

- The request is the bench's: a sub app loads and runs `module/condition/if/basic/Condition.test.goal` (about 209 KB). The root start is the same goal in a root app (about 3,600 KB).
- **Bytes per birth:** `GC.GetAllocatedBytesForCurrentThread` around one birth, repeated 2,000 times.
- **Births:** counters put in the constructors, in a throwaway worktree, mean of 10 starts. The worktree is removed.
- **The owner search** is the one figure taken from allocation sampling, not from a per-birth measurement (see row 1).
- `TieredPGO=0`, no key in the environment.

## The table, biggest first (by what a request pays)

| # | Where | What is made | Who asks for it | Bytes for each | Per request | Per root start | From |
|---|---|---|---|---|---|---|---|
| 1 | `type/this.cs:975` `Owns`, walked by `type/list/this.cs:361` | a closure and a delegate for **every type** asked whether it owns a C# class | nobody: 131 of the 142 types own no C# shape | about 80 | 284 asks = **about 23 KB** | 1,006 asks, about 90 KB | 4bfd09c61 (09-27), edb6afa1a (09-30) |
| 2 | `actor/context/this.cs:19, 284` and `:161`, `:69`, `:299` | two `ConcurrentDictionary`s, a trace, a `Stack`, an `AsyncLocal` | see below | 728 + 728 + 584 + 32 + 24 = 2,096 (a child context is 2,816 in all) | 4 contexts = **8 KB** | 4 contexts = 8 KB | d7ba146bd (02-06), 5a480a672 (04-14), 48712efa2 (10-18) |
| 3 | `event/list/this.cs:58` | an item's moments (`event.on`), to find that nothing is bound on it | nobody, when nothing is bound | 232, plus the dictionary's entry (read) | 20 = **4.6 KB** | 39 = 9 KB | f71d37fa7 (10-29) |
| 4 | `text/this.cs:295`, `number/this.cs:48`, `choice/this.cs:43` | a new `type` for a value born through a C# conversion | usually nobody: the value is stored or compared | number 288 (120 with the type in hand), text 280 (56), choice **808** | about 14 = **about 4.4 KB** | about 14 | 990faa11e (10-19), a62c2da21 (10-30), fb0c7f778 (10-18) |
| 5 | `path/file/this.Operations.cs:340` `Reach` | a `path` object for every folder on the way to a file, made to ask it one thing: is it a link | nobody asks for the path; only its text | 120 a segment; a whole 8-part walk is **6,440** | 4 walks: 26 KB, of which about 4 KB is the path objects | 37 walks: 237 KB, about 35 KB of it paths | 432c53ba6 (12-19), walk from f5cc34d3f (10-22) |
| 6 | `actor/setting/this.cs:421` | a `Data` over the kept setting, only to carry an error | only a refused setting | 112 (of 184 for the whole ask) | 20 = **2.3 KB** | 7 | 2b2affc29 (12-20) |
| 7 | `call/this.cs:172, 176` | a lock object and a case-blind `HashSet` on every frame | only a tagged frame; only a call with arguments | 24 + 64 | 21 frames = **1.8 KB** | 21 = 1.8 KB | cc0328a94 (09-28), 42b6d908a (10-21, a rename) |

**Rows 1 to 7: about 48 KB of a request's 209 KB, a bit over a fifth.** Row 5 counts only the path objects.

## Paid at a root start, not by a request

| # | Where | What is made | Who asks | Bytes for each | Per root start | From |
|---|---|---|---|---|---|---|
| 8 | `goal/step/action/this.cs:42, 48, 83, 85` | each catalog action's own moments (232), empty child step list (120), empty `Default` list (144), and a `Property` list (144) that the maker replaces at once | nobody: a catalog action never runs, takes no clause, holds no default | 640 of the action's 968 | 147 actions = **94 KB** | 6744edf00 (10-28), 14c08aa2d (10-18), f791633f2 (09-24) |
| 9 | `type/list` `Enlist` (`Code.cs:320`) | a kind object for every `[Format]` of every file type, with `MakeGenericType` and `Activator` | a file's extension or MIME, when one is looked up | 664 | about 140 = **93 KB** (read: some lookup needs the table, not each object) | 6ebe182eb (10-15) |
| 10 | `type/this.cs:963` `Alias`, `:983` `Internal`, `IsNested` | the type's empty kind, made only to be asked whether it has an alias of its own | nobody: most kinds have none | 336 | 162 = **54 KB** (2 per request) | 0faa3ca46 (10-15) |
| 11 | `goal/step/this.cs:57, 67` | each step's warning list, property list and line | a warning, a property: most steps have neither (read) | the whole step is 1,376; a program action 824, the same four as row 8 | 14 steps | e4eda93b0 (10-21) |

## Notes

**Row 1.** The bytes come from the sampled profile of a request (`Func<OwnedClr,bool>` 17 KB and its closure class 6 KB). One ask alone measures 88 B for a type that owns nothing. A loop over all 142 types in the probe measured only 3.2 KB, because the runtime can put a closure on the stack when it inlines the call. In the running request it does not. The answer is also searched for again in each sub app, though the classes searched for are plang's own (`variable.code.Variable`, `.Hop`) and every app gets the same answer.

**Row 2, who asks:**
- `_wrapperCache`: **nobody, ever.** Its only door, `GetOrCreate<T>`, has no caller anywhere, tests included. That is dead code as well as a birth cost.
- `_data`: the `timer` module's two actions (through `IStatic`), and tests.
- the trace: only `%!app.trace%`.
- `_cancellationStack`: only `on.timeout` and a test run.
- `_running`: only when an event runs.

**Row 10** is what is left of 79b1c3747: the kind became lazy, but `Alias`, `Internal` and `IsNested` read it to find an own value, so naming every type at start still makes their kinds.

**Row 5, the rest of a walk.** Of the 6,440 B for 8 parts, two shares are measured: the path objects (8 × 120 = 960) and asking each for its link (8 × 192 = 1,536, a `FileInfo` each). The other **about 3,900 B is not broken down**. By reading, `Reach` makes two texts for each part (`string.Join` of all parts so far, then the root put before it), so they grow with the depth; it also makes the split of the path, a stack, a list and an `Append` iterator for each part.

**Row 4.** Asking the `kind` of a type born this way also reads the class's `[Format]` attributes each time: about 4.9 KB. It happened twice in a root start and not in a request.

## Looked at and not worth a row

- `data` itself: 112 B. About 94 a request, but they are results somebody takes. Row 6 is the exception.
- A `path` from `At`: 120 B, lean.
- `types[typeof(x)]` asked again: 0 B.
- `call.action` and `call.step` beyond row 7: about 200 B each.
- `bool`, `datetime`, `duration`, `dict`, `list` constructors: read, nothing made that the value doesn't hold.

## Not covered

- One goal, with no events bound, no loop, no llm, no http. A loop or an llm step would weigh the value types differently.
- A goal's first decode from its `.pr` is shared by the server app and its sub apps, so rows 8 and 11 don't show in a request.
- Time was not measured, only bytes.
