# never-set stage 1 (4f313070b against 71cf00d89): NEEDS WORK

The rule works for the ordinary step and costs nothing per run for the program's own variables. One thing breaks a
promise of the plan's section G: a path of plang's own is now read twice, and whatever runs inside it runs twice.

## Behaviour

1. **(P12, one question, one answer) A `%!app…%` path is read by the check and again by the action.** A method or a
   `%!goal%` shortcut in an index runs twice. New in this commit (probe on both trees):

   | step | runs at 71cf00d89 | runs at 4f313070b |
   |---|---|---|
   | `%!app.actor[%counter.next()%].name%` | 1 | 2 |
   | `%!app.goal[%!goal.name%].name%` | 1 (the shortcut goal) | 2 |

   `Index.IsLookup` is true whatever its key does, and `Runs` asks the root only
   (`type/item/variable/this.cs:136`). Both should ask what is inside too: `Index.IsLookup` is
   `Inside.All(v => v.Code.IsLookup)`, and "does reading me run a goal" includes `Inside`. G1 and G2 have no test on
   an index.

2. **Reading by name was not covered.** `list.first/last/get/count/contains/indexof/join/reverse/flatten/remove/set`
   on a name never set answer `NotA` ("'nme' is a null, not a list"). `variable.get(Name=%nme%)` succeeds and the
   program goes on; a later step then complains about `%!data%`, which the developer never wrote. b25e98e3c is for
   this; it is not reviewed here.

3. **`cache for %d%` where the action removes `%d%`** ends in a NullReferenceException (`Duration` is read in `End`).
   By reading it predates this commit. Rechecked with stage 3.

## OBP

4. **(P2) `property/this.cs:53` `IsName` is a type test** (`IName`, or `== on.@this`). `IName` says "this slot takes a
   name", and the rule needs "this slot doesn't read". The two differ, which is finding 2. New.
5. **(P9) `Missing` and `Unreached` answer an exception object** (`VariableNotFoundException`) so the caller can take
   `.Error` off it (`action/this.cs:442`, `variable/this.cs:267`, `event/clause` through the action). A variable asked
   why it isn't there should answer an `Error`; the one place that throws (`text/this.cs:161`) wraps it. New.
6. **`property/this.cs:227` catches `InvalidOperationException` and four others and answers "no names".** A plain .NET
   exception means plang is broken, and here it silently turns the check off for that option. Removing the whole
   `try`/`catch` turns no test red. New.

## Deletion test (mutated in a worktree, all C# suites)

| Removed | Red |
|---|---|
| `Runs` skip in `Missing` | `Set_OfAShortcut_RunsItsGoalOnce` |
| `frame.Record` in the clause | H7 ×2, `Added_InsideTheRecovery…`, `ErrorInPlay_DuringRecovery…` |
| the after-moment skip in the clause | `ATimeoutsVariable_RemovedByTheAction…` |
| the `try`/`catch` of finding 6 | **none** |
| `FixSuggestion` null for a `!` name | **none** |
| a `!` member holding nothing answering null (`code/Variable.cs:37`) | **none** (C#) |
| `Unreached`'s `IsLookup`/`Runs` guard | **none**: a failed read would call the method again |

## Older smells in touched files (boy scout)

- `goal/step/action/this.cs`: `DispatchAsync` (the suffix), 50f6711de or earlier. New beside it: `Read`/`_read`, a
  verb naming a list of variables.
- `module/llm/code/OpenAi.cs` (982 lines): private static helpers that are verb+noun and belong on their types
  (`BuildParamSchema`, `ComputeCacheKey`, `ParseToolCalls`, `ToApiMessages`, `ResolveImage`,
  `MapPlangTypeToJsonSchema`, `ExtractResponse`), older (564c49936 or earlier). That is a refactor of its own, so
  it is the architect's call whether it rides this branch.

## Measured

- **Release, per run, parent and branch, two rounds (TieredPGO off):** identical for calls with 0 parameters
  (14,336 B), 1 and 3 literal (18,968 / 24,203), 1 and 3 variables (21,609 / 32,129), `set` and `math.add`
  (7,328 / 8,144). **A `%!app…%` read went from 8,874 to 10,721 B (+1.8 KB, +21%)**, the double read of finding 1.
  The coder's Debug 160 B per action and 192 per variable does not show in Release. Times at load 20-50 say nothing.
- **Bench birth and request:** bytes and held memory the same as 71cf00d89 (rows in `Tools/Bench/record.md`, load
  36-41, times not comparable).
- **Two runs at once** over a freshly loaded call with parameter rows: 1,200 runs, all stopped.
- **A sub app first on a shared goal's call rows:** it is collected afterwards, and the parent's run is right.
- **Ways past:** a recovery's action and a task body are asked when they run; a task's stop goes to the error channel
  and the caller goes on; a clause under `on.event` is asked. `call Foo city=null` now binds null over the caller's
  `%city%` (E8/E9, intended).
- **G4** green in the sweep. **plang** 342: 333 pass, 2 fail (`TextForEachDoesNotIterateChars`,
  `ForeachDictionary`, both waiting for a rebuild), 6 stale, 1 skipped.
