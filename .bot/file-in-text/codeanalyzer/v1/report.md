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

## Second part: the teaching (7960fa925) and the coder's fixes (097d3042d), read at a60de8a6c

**PASS.** Both fixes are right. The teaching has four places against each other or out of date; none was measured, I read them.

**The fixes.** Finding 1: the `catch` is gone and `AFolderThatCameBack_WorksAfterAQuestionThatFailed` holds it for `if` and `assert`. Finding 5: the three comments are right. A correction to my table above: removing the `catch` did turn one test red, `EqualAndEmptyEdgeTests.AFolderThatCannotBeListed_AskedIsEmpty_AnswersItsOwnError` in Types; my filter didn't include that class. It asked the operator with no step around it, and f2f12c889 moves the claim to a step.

**The teaching.**
- **T1. `os/system/modules/condition/if.notes.md:32` and `assert/compare.notes.md:27`:** "or the step calls it a variable (`variable %report% …`, whatever verb follows): ask variable.defined". "Whatever verb follows" takes in `if variable %total% is empty` or `is 5`, against the same bullet's end (contents are a comparison). `defined.description.md` says it narrowly: "calls it a variable and asks whether it exists". The bullets could say that.
- **T2. `condition/if.notes.md:35`:** "`if <file> exists, call A, else call B`: file.exists first … `file.exists(Path=<file>)`". Line 33 now limits `file.exists` to a name written in the step; line 35 doesn't. `file/exists.description.md` ("when the file is there") and `file/module.description.md` ("or a variable the goal shows to be a path") don't either, against `variable.exists` for any `%variable%`.
- **T3. `os/system/builder/llm/templates/decider.state.template:22`:** the first sentence gives "a fact about a FILE … whether it exists" to the file's module; the next gives "whether the thing a %variable% holds or points to exists" to the variable module. A `%variable%` holding a file is both. The first could say "a file or web resource the step names by its written name".
- **T4. `os/system/modules/variable/module.description.md`,** sent with the module question (it is in `pick_golden.json`): still only "asking whether a variable was ever set is done here". The module now also answers whether the thing a variable holds is there. Out of date.

Said twice: the long bullet is word for word in `if.notes.md` and `assert/compare.notes.md`, sent together only when a step lists both. `if %report% is set, call Go` is an example in both `if.examples.md` and `defined.examples.md`.

**Run at a60de8a6c:** `EqualAndEmptyEdgeTests`, `FolderIsItsPathTests`, `PickListTests`, `PickOptionTests`, `LineTwinTests`, `ConfirmTemplateTests`, `ConfirmActionTemplateTests`, `KeptStepTests` green (the pins at 63136256a; no `os/` change after). `ModulePageTests` 7 of 8: `ATeachingFileThatCantBeRead…` makes a file unreadable by its mode, and this container runs as root, so it reads it anyway. Not the branch's.

## Files read

Whole: the 16 production files (`IEvaluator.cs` through its diff, which is nearly all of it), `FolderIsItsPathTests.cs`. The other test files by excerpts or by name only. `test/plan/file-in-text` and the C# sweep weren't run: the coder's gate comes after the teaching.
