# tester v1 — permission-gate

At cfc2f2c5d. Security then found a blocking hole (decision 49) whose fix changes every file verb: the gate and the
faults below are to be run again on the fixed head.

## The gate, at cfc2f2c5d

`./dev.sh full`: C# 10,717 cases, 10,682 pass, 1 fail, 34 skipped; the one is `ATeachingFileThatCantBeRead_…` (root).
`plang --test`: 406, 405 pass, 0 fail, 0 stale, 1 skipped.

## Llm tests live

`--test.setting.llm=live`: 406, 405 pass, 0 fail, 1 skipped. No file rewritten; the key is not in the log.
Control, so live is known to ask: with no key, `plan/schema/module/llm` is 6 tests, 5 fail asking for one.

## Faults put into the code (each reverted), 605 gate, archive and http tests, clean: 0 fail

| Fault | Where | Red |
|---|---|---|
| no second ask: the events' ok opens | `this.Authorize.cs` | 21 |
| a waiting check isn't handed back | the same | 25 |
| `Clear` deletes a folder without asking | `file/this.Operations.cs` | 7 |
| `Clear` takes an ordinary file too (undoes 37) | the same | 5 |
| a move with overwrite doesn't clear its target | the same, `PerformTransfer` | 4 |
| no `MoveOverItself` | the same, `Transfer` | 4 |
| a stream written straight to its place | `filesystem/this.cs` | 15 |
| the `.part` left behind on failure | the same | 13 |
| the replaced file's mode not kept | the same | 2 |
| a link's place not asked | `file/this.Operations.cs`, `List` | 8 |
| a refused place asked again | the same | 2 |
| a link into an app's stores is not left out of a listing | the same, `Shows` | **0** (Modules classes only; to run against Runtime on the new head) |
