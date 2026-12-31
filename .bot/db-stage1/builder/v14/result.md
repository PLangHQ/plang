# v14: run 10, the builder's part (planghost)

## Needs the coder
1. **An added setup step doesn't run for a second app in the same process.** `setup/AStepAddedBetween` is red:
   `select product, note` finds no `note`. By hand as two processes it passes; as two `run app` in one process it fails,
   in a plain run and under `--test`. By reading: `module/db/code/sqlite/this.cs:86-88`, `IsReady` ("all of its setup
   has run on it, as somebody found since it was opened") is kept on the open database, which the next app on the folder
   shares. Not proven by a change to the C#. It matters where an app's setup changes while the process runs.
2. **The build accepts a `Source` the step doesn't say.** After `DataSourceUnfit` ("say it in the step, in data source
   data") the writer added `Source=data` at the retry and it **built**, in a goal set to `shop`: an insert and a delete
   on the main database. The teaching now stops the writer (30 of 30), but nothing in code holds `Source` to the step's
   words, and the brief says this message is for the programmer. It should not reach the writer, or the code should
   refuse a `Source` the words don't have.
3. **A false warning:** `like '\%apple\%'` gets `TextNotSaid` (`'%apple%'`): the text is compared without the `\`.
   The `.pr`'s SQL holds `like '%apple%'`, a literal (the handoff expected both `\` there); the test passes.

## Decided here
- **`module.notes.md` is rendered for the writer.** It only reached the decider's state, so point 7's rules would never
  have reached the writer. `properties.template` prints it once under `## Every db action`; `decider.state.template` no
  longer takes module notes (no module had any, so the decider's prompt didn't move from that). `catalog.md` says so.
- The rule that a name is taken from `This app's tables` moved there too (it stood in four actions).
- **One sentence more than the brief:** a refusal that says `say it in the step` is the programmer's (see 2).
- **`AStepAddedBetween.test.goal`:** it could pass only once, since no step may delete the copy's `.data`. Each run now
  has a folder of its own, and the copy's `start.pr` is removed after it has run: left there, `NoBuiltGoalIsRefused`
  was red after any `plang --test`.

## Measured, uncached, throwaway app under `scratch/` (removed)
| | English | Icelandic |
|---|---|---|
| 11, data sources (20 steps, and 4 `create data source` in Setup) | 24/24 first answer | 24/24 first answer |
| 12, table only another source has (5) | 5/5 refused, no `Source` added | 5/5, the same |
| 13, the words of a `where` (10) | 10/10 first answer | 10/10 first answer |
| 14, begins with delete (10, 3 of them `drop table`) | 10/10 first answer | 10/10 first answer |

- 12 before the added sentence: in each language 2 of the 5 built with `Source=data`. After: three runs of each, 30/30.
- None stopped that shouldn't have. `create data source temp` stopped, rightly: SQLite takes the name.
- Keys in the scratch app: the first run ended `MissingLlmKey`, the second built.

## Built
- The 8 stale tests, the coder's 5 and `test/plan/db/start.goal` (64 goals, cache=skip).
- The five old `.pr` folders. The rebuild also binds `variable.set` and `file.read` events to those actions; the old
  `.pr` bound every action and every step. `Old`/`IsOld` are out of `BuiltGoalWalkTests`.
- `plang --test`: 587, 585 pass, 1 fail (`AStepAddedBetween`, 1 above), 0 stale, 1 skipped. Only that test's goal
  changed after this run; `plan/db/module/db/setup` was run again: 5 pass, the same 1 red.
- `BuiltGoalWalkTests` 1/1. Wire 705: 700 pass, 5 skipped. Decider fixtures green; `pick_golden.json` re-pinned (only
  the new example lines). `ModulePageTests` 7/8 (the old red), `TypePageTests` 10/10.

## Seen, not this branch
A retry can drop a clause and the build says all is well: `delete '…' recursive, ignore if not found` built without the
`on.error`, after "on.error isn't one of step 0's actions" (the decider hadn't listed it). For the backlog.
