# file-in-text: review of the C# (8b03d0c29..738e44ed8)

**PASS.** Nothing blocks. Finding 1 is a deletion that should go in this branch. Findings 2 and 3 are consequences of the design that Ingi should hear. The teaching isn't under `os/` yet and isn't reviewed.

## Findings, by pattern

### One door for a failure

**1. `PLang/app/data/this.cs:702-709`: the new `catch` in `Data.IsEmpty` isn't needed, and it leaves a variable failed.** Brought in by the branch.
- `assert %dir% is empty` on a folder that's gone: the step answers `NotFound`, and `%dir%` itself is left failed. With the folder put back, `write out %dir%` still answers `NotFound`, though writing a folder asks the disk nothing.
- `assert` hands `IsEmpty` the variable's own Data (`assert/code/Default.cs:22`), so `Fail` lands on the variable. `if %dir% is empty` hands it the option's carrier, and the variable is fine.
- With the `catch` removed (`return Success && await value.IsEmpty(_context);`): the same key and message, no test red (folder, evaluator, compare and equal-and-empty classes), and `%dir%` is not left failed. `contains` already throws this way.
- By reading, runtime2 failed the variable too, through `directory.Value`. The branch removed `Value`, and the `catch` is what keeps the old effect.

### A text shows what `write out` shows: two consequences

**2. `PLang/app/type/item/text/this.cs:193`: a path built from a file variable now holds the file's content.** Brought in.
- `read 'a.txt', write to %c%`, then `save 'x' to "%c%.bak"`: writes a file named `CONTENT.bak`. Without the line it wrote `a.txt.bak`.
- The same holds for any partial template that becomes a path: delete, move, copy, read.
- `"%c!path%.bak"` gives the path's `a.txt.bak` (checked).
- The plan's table speaks of `set` and `write out`, not of a path. It follows from the rule, so it is Ingi's to hear, and the teaching's to say.

**3. `PLang/app/type/item/text/this.cs:193`: what else a text now loads.** Brought in, by design.
- An error message: `throw "cannot use %c%"` carries the content. If the file is gone, the step answers `NotFound` and the developer's own error is lost.
- A url read but not used: `"see %r%"` now sends a GET and puts the body in. A `path` value holding a url stays the address.
- A prompt: the llm gets the content, where it got the path. That is the point of part 1.
- A file that is large is read whole into memory, as `write out` does.
- A secret stays `****` in a text and written directly. The same file twice is read once. A list's row shows the content both with and without the line.

### Older, in touched files

**4. `PLang/app/type/item/directory/this.cs`: two values of one folder aren't equal.** Older than the branch.
- `assert %dir% == %dir2%`, both read from `box`, fails with `Expected: == "/box", Actual: "/box"`.
- `%dir% == "/box"` is `EvaluationError`; a path compares with a text.
- `FolderIsItsPathTests` pins the second and `%dir% == %path%` unequal. With "a folder is its path", I'd put it to Ingi (backlog).

**5. Comments and names.**
- `path/this.Operations.cs:171-175` says `if %path% exists` goes through `AsBooleanAsync`. It is `variable.exists` and `Exists` now. Brought in.
- History comments: `text/this.cs:4` and `:380`, `data/this.cs:312`. Older.
- `LoadAssemblyAsync` (`path/this.Operations.cs:117`) keeps `Async`. Older.

## The mutations

| Mutation | Red |
|---|---|
| the text's `Open` line removed | 5 in `FileInTextTests`, 2 in `EveryTypeInTextAndExistsTests` |
| `Exists` removed: content, directory, image, json source, source | each its own test |
| a folder writes its name | `AFolderWithASecretName…`, the `.plang` round trip |
| `path.Create` no longer takes a directory | the option tests (copy, delete, list) |
| `directory.Create` no longer takes text | `AFolder_SavedToAPlangFile…` |
| `variable.exists` answers as before | 4 in Modules, 4 in Types |
| `variable.defined` asks the value | the `IsDefined` tests |
| assert asks the operator directly | `EachAction_AsksTheAppsEvaluator` |
| `Data.IsEmpty`'s `catch` removed | **none** (finding 1) |

All reverted; probes deleted.

## The locked core

The golden matches the plan's table and decisions 12 and 15: `Exists` on `item` with overrides on content, directory, image, json source and source; `directory` without `Listed`, `Open` and `Value`; `variable.defined`. `path.Exists` becomes the override with no golden line. `path` taking a directory and `directory` taking a text are behaviour, no member.

`IEvaluator` went from three `Evaluate` methods to one. It is the module's own `[Code]` interface (decision 11), so an app's own evaluator written for the old one won't load.

## `exists` on a refused path

`variable.exists` answers `PermissionDenied`; `if %p%` with no operator answers no; `assert %p%` fails. This is decision 10. How a developer's `if %p% exists` answers depends on the teaching.

## Bench

Bytes per step, `DOTNET_TieredPGO=0`, 5,000 runs, two rounds, this box (i7-8665U), tip against the tip with the `Open` line removed:

| Text | with | without |
|---|---|---|
| a text and a number | 11,216 B | 11,216 B |
| a list | 11,968 B | 11,968 B |
| a file twice | 10,984 B | 10,176 B (wrote the path, not the content) |

A plain value costs nothing more. A file costs about 400 B per occurrence: `content.Content` hands out a new Data over the held bytes each time. Times were too noisy to read. No `record.md` row: the architect scoped the bench to this, and the 300 s rests weren't needed. The `if`/`assert` change wasn't measured.

## Files read

Whole: the 16 production files (`IEvaluator.cs` through its diff, which is nearly all of it), `FolderIsItsPathTests.cs`. The other test files by excerpts or by name only. `test/plan/file-in-text` and the C# sweep weren't run: the coder's gate comes after the teaching.
