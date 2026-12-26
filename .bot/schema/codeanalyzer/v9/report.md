# schema v9: 4b0313b71 (decision 98), and whether it can go on runtime2

**Verdict: PASS.** It fixes what it says, goes on runtime2 cleanly and the gate is as green there as without it. Nothing
pushed to runtime2, no branch made.

## On runtime2 (a9fe0e380 + the commit, worktree removed after)
- `git cherry-pick --no-commit` applies with no conflict, 8 files.
- C#: Types, Wire, Data, Generator, Runtime green. Modules 1 red of 3144:
  `ATeachingFileThatCantBeRead…`, the known one (we run as root, so the file is readable).
- plang: 346, 345 pass, 0 fail, 1 skipped (`DurationPartsAndCompare`).
- With the commit's tests and without its code, the four new or changed tests are red, so they test the fix.

## The change
- `action.Same` compares the two as formal writes them. Probed: the same call, request, `set` and dict are the same; two
  goals, two targets, `5` against `"5"`, two dicts differ. Whose decision: the action's, and it asks its own writer.
- `llm.query.Build` reads `Format` before using it.
- `action.Goal` had no caller.

Small, neither holds it back:
- `[app.Attributes.Goal]` (`module/window/call.cs:15`) now has no reader; 98 says it goes too, and the commit leaves it.
- By reading, not run: formal writes a value of type `sensitive` masked, so two actions that differ only in such a literal
  are the same, and a recovery differing only there is refused.

## The same fault elsewhere
Unread, a literal row answers its type: `"text"`, `"number"`, `"dict"`, `"goal"`, `"path"`, `"choice<operator>"` (run).
Searched all of `PLang` and `PlangConsole` for `ToString()` and interpolation on a row's or a `Peek`'s value:
- the rows asked directly hold a variable or a reference, which answer themselves (`keep.IsAnswer`, the pick's `Name`,
  the fingerprint's variable option), or use `RawText` (`goal.call`, `Callee`, `OpenAi`);
- a handler's own property is not the row: `timer.end(Name="a")` ends timer `a` (run);
- the rest is error messages, where the type's word is 48's intent.

**No second case of the fault found.** Not searched: an `is item.text.@this` test on a value nobody has read, which is
another way to the same mistake.
