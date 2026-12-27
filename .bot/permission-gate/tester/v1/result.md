# tester v1 — permission-gate

At cfc2f2c5d. Security then found a blocking hole (decision 49) whose fix changes every file verb: the gate and the
faults below are to be run again on the fixed head.

## The gate, at cfc2f2c5d

`./dev.sh full`: C# 10,717 cases, 10,682 pass, 1 fail, 34 skipped; the one is `ATeachingFileThatCantBeRead_…` (root).
`plang --test`: 406, 405 pass, 0 fail, 0 stale, 1 skipped.

## Llm tests live

`--test.setting.llm=live`: 406, 405 pass, 0 fail, 1 skipped. No file rewritten; the key is not in the log.
Control, so live is known to ask: with no key, `plan/schema/module/llm` is 6 tests, 5 fail asking for one.

## As a user that isn't root (`nobody`, a throwaway app, formal steps)

| Case | Answer | On disk after |
|---|---|---|
| `file.save` over a writable file in a folder that can't be written | goes through | the new text |
| `archive.pack` to a writable archive in such a folder (34) | error, names the folder and says why | the old archive, whole |
| recursive list, one folder unreadable | the other files listed, `skipped` = `/data/closed` | |
| list of the unreadable folder itself | `IOError` | |
| recursive copy, delete, pack of a folder holding it | `IOError` naming it | no copy, no archive, no file deleted |

All as the plan says. No test runs them (the suites run as root). The pack's refusal is keyed `ServiceError` with
`UnauthorizedAccessException:` in front of its words, where the others say `IOError`: cosmetic.

## The four that were red once

40 rounds of the four alone (load 29 to 48, 16 busy processes) and 6 whole schema runs (load 40 to 75, 8 busy
processes): none failed once. Longest whole-case times are below, setup included.

| Test | Alone | In a full run | Verdict |
|---|---|---|---|
| `S626_NothingOfTheAnswer_IsInTheError` | 4.0 s | 1.0 s | **the test** |
| `S219a_DoublesWithOneHash` | 7.0 s | 47 s | **the test** |
| `FiftySchemas_EachBuiltOnTheOneBefore_AreRead` | 4.1 s | 6.6 s | **the test** |
| `S537_ARowTakenOut_…` | 3.6 s | 19 s | **not decided** |

- **S626.** It asserts that `4411` is nowhere in `%!error% …`, which is the whole record printed:
  `{"id":"a1d0e587a908",…,"createdUtc":"…T20:12:45.9162325Z"}`. A random 12-hex id and seven digits of a second can
  hold `4411` by themselves, roughly 1 run in 2,000. Assert on `%!error.Message% %!error.Detail%`, or use a mark that
  digits and hex can't make. (By reading what is searched; not caught failing.)
- **S219a doubles.** Its limit is `24 × max(small run, 0.25 s)`, so as little as 6 s. Its big run alone took up to 4.5 s
  here (47% of its limit then), and in full runs about 35 s, passing only because the small run was slowed too. When the
  small one lands in a quiet moment it goes red. Its sister has `least: 2.5` (60 s) for this; give it the same.
- **FiftySchemas.** `Within(10, …)` (`SchemaPartEdgeTests.cs:429`). 60 s, as the others of its kind (my note 11 on
  `schema`).
- **S537.** It asks that a value, its list and a row are collected after 40 rounds of GC. 184 cases passed; I couldn't
  make it fail, so I can't say which it is. Nothing I saw points at the code. Its failure names what is still held
  (`value`, `list`, `row`): if it goes red again, that line is what to keep.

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
