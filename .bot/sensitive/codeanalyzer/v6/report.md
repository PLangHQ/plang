# sensitive 56 and 50 (04bb0a067, 984591f28), read at 666c23525: NEEDS WORK

56 does what it says and its fixes are pinned. 50 has a hole: seven steps that failed on a missing option now
succeed or crash.

## Run by me
- C# sweep on the merge: Modules 72 of 2611 red; Types, Wire, Data, Generator, Runtime green. The 72 are the
  stage-2 tests (`SensitiveSentTests`, `SensitiveLeavingTests`) and `ATeachingFileThatCantBeRead…`.
- Every action with no option given, and most with one left out, with decision 50's new line in `data/this.cs:583`
  and without it (one binary, switched by a variable; reverted).
- The join on runtime2 (d200c5ae4) and on the branch (moot since 58, see below).
- Queries with a field from a plain name, a variable, a secret, nothing, and inside a loop.
- Mutations undoing 56's fixes (reverted, worktrees removed).

## Findings

### Pattern 12 (a question several members answer): "was it given?" was answered by the leftover error

**1. High: `goal.call` with no goal answers ok.** `module/goal/call.cs:61`: `if (await Name.Value() is not { } goal)
return Name;`. `Name` is now untouched, so the step succeeds and calls nothing. Before: `CreateItemDeclined`.

**2. Medium: `condition.compare` with no `Operator` answers ok.** `condition/code/Default.cs:45`,
`From(operatorData)`. Before: failed.

**3. Medium: five now throw a NullReference.** `setting.save`, `setting.remove` (`setting/save.cs:19`,
`remove.cs:16`: `(await Setting.Value())!`), `terminal.start`, `terminal.open`, `browser.start`. Each answered that
the option was null before.

Every other difference is better (`ValueRequired: 'path' has no value`). The limit of my run: with one option left
out, the others were given `"1"`, which may fail first and hide the omitted one; and the terminal, browser, http,
llm, task, window and screen modules were only run with nothing given.

The root is that nothing checks a required option: each handler trusted what the read left behind. A check in one
place (the generator knows which options are required, as its `IName` guard does) covers these seven and the next.
That is a shape for you; a line per handler also closes it.

### A holder's `ToString()` taken for its contents (asked, for 58)
- `module/terminal/type/program/this.cs:113,138` (stage 2's file, by reading): a program's parameters and its
  environment take `value?.ToString()`, so a dict there reaches the program as its text, and with 48 an unread part
  would reach it as its type's name. Stage 2 has to take these from the parts too.
- Nothing else found by a search of the value uses: join, group, index and contracts go through `Letters` (58);
  unique and sort compare; an action's fingerprint takes a variable's name. The search was a grep, not a proof.

The join's cost: not a finding now. 58 replaces `Look` and `ToString()`. For when 58 is measured, the numbers before
it, 2,000 small dicts: runtime2 4,493 KB, 666c23525 25,548 KB; texts 1,336 and 1,274 KB.

## The questions

**Actions that told "not given" from "given and empty" by the error:** findings 1–3.

**`where: {field: %name%}`:** works, written `%f%` or `"%f%"`. In a loop the field is read again on each pass, for
`where`, `group` and `order`. A secret field is refused by all three, an unset one is `VariableNotFound`. A query kept
in a variable holds the field it had when it was set.

**Separators that were accepted and aren't now:** a variable holding a datetime, date, duration, guid, path, list or
dict. A number or a bool is still a text. All are refused by a `text` slot too, so I see no problem. A literal
`Separator=1` fails in the reader, as it did before.

## Checked and fine
- v5's findings: the separator, the field name, the directory and `dict.Contains` stop, each with a test; decision 40
  has its test; a path under `startswith` has its guard.
- 56's own: a failed element, a failed group field, a contract that can't be read, a secret contract, the template's
  advice: each goes red when undone.
- The index rows now assert `SecretInside`. The slot hop (`Index.cs:57`) still goes back to `ToString()` with
  nothing red: the path is read first and stops there. My v5 advice (a dict under `****`) couldn't reach it. Not a
  finding.
- Bench (the write path and a request app): birth 53 KB / 2201 KB, request 240 KB / 4080 KB, held 2.2 MB, against
  55 / 2205 / 244 / 4080 on d3987ee72: inside the bands. `plang --test` 338 pass, 0 fail. Times at load 19 say
  nothing. Row added to `Tools/Bench/record.md`.
- Nit: `identity.cs:91`, `settled =await`.
