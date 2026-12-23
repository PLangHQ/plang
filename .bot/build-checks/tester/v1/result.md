# tester v1: build-checks — FAIL (small)

Code at c17a1f651, parent runtime2 0ea52f1b5. The branch moved to 51e35e64f during the run (records and backlog only).

## Gate (`./dev.sh full`)

| Project | Branch: run / failed / skipped | Parent: run / failed / skipped |
|---|---|---|
| Modules | 1943 / 1 / 6 | 1929 / 1 / 6 |
| Types | 1096 / 0 / 4 | 1096 / 0 / 4 |
| Wire | 694 / 0 / 5 | 692 / 0 / 5 |
| Data | 962 / 1 / 7 | 938 / 0 / 7 |
| Generator | 195 / 0 / 4 | 195 / 0 / 4 |
| Runtime | 1497 / 0 / 6 | 1479 / 0 / 6 |
| plang | 336: 335 pass, 1 skipped, 0 stale | 335: 334 pass, 1 skipped |

- Modules red on both: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root). Known.
- Data red on the branch: `TenThousandDistinctNames_WithAnEventBound_HoldNoMoreThanWithNone` (load about 20, the known load flake). Its class alone: 9 of 9, three times. Whole Data project alone: 962, 0 failed.
- `Code_Start_ADllRecordThatDoesntRead_IsTheAnswer` stayed green. No new red name.

## Findings

### 1. A decider that fails during the ask is handled as a refused answer (fix)

`Match` calls `Confirm` inside itself, and `Compile` has `goal.call(Name="Match"); … on.error(Recovery=[FixSteps])`. So an HTTP failure of `llm.decider` in `Confirm` reaches `FixSteps`, which:

- calls the writer, with this text, the placeholder unresolved:
  `Steps %!error.Details.steps% were refused: 400 Bad Request: {"error":{"message":"decider is down"}}. Answer again only these steps, one line each, starting with its [i], in formal.`
- matches again, which asks the decider again, and ends with `HttpError`.

Run as a whole build, for a number and for an action (`TesterDeciderFailsProbe.cs.txt`, `decider-fails.txt`): writer asked twice, decider asked 4 times, no .pr.
Parent, same number case (run): writer asked once, the build ends `UnwrittenNumber` with the decider's error in its list, no .pr.

What follows by reading, not run: if the decider is back by the second ask, the writer has been told that steps were refused, with no step named. Whatever it then answers is taken for the open steps, so a right first answer can be replaced.
The plan says an error from `build.match` means one thing: refused. An error from `Match` no longer does. It needs a decision in the goals (the plan's own shape has the hole): for example `FixSteps` only on `StepsRefused`. That is the builder's and yours.

### 2. Plan test 15 passes with `clear` built as `remove` (false green)

`ClearThenAdd.test.goal` asserts `%cart% is null`, adds, asserts the count is 1. All of that is also true after `variable.remove`. Run (`probe/rm`): set a list, `variable.remove`, `assert.isNull`, `list.add`, `assert.equals(1, %cart.count%)`: passes.
`remove` is one of the misbuilds the plan's own table lists for this step ("removed 2"). The committed .pr is right (`variable.set`, `Value=null`, read for all three `clear` steps), so only a rebuild that goes wrong would slip through.
Suggestion: after one `clear`, a step that asks whether `%cart%` exists and asserts true. `variable.exists` answers whether the variable is initialized: true for a null, false once removed. Builder's goal and rebuild.

### 3. Plan test 12's loop item has no test (missing test)

Test 12 names a call's parameter, a loop's item and a task. The parameter (`ANullACallKeeps_IsBornInTheCall_TheCallersStaysNull`) and the task (`AnAddToACallersNull_StartsTheTasksOwnList`) are there; no test loops over nulls and adds to the item. Behaviour is right (run, `probe/nulls`): the list is born on the item, the rows stay null.

### 4. No whole build where the decider says yes (missing test)

`RefusedAnswerBuildTests` has the denial and the nothing-to-ask cases. The plan's headline, asked, yes, the writer's code saved, is tested only at `build.match` with a hand-made `Confirmed`. So `Confirm`'s last step has no test that a yes reaches it. Behaviour is right (run): writer once, number and action asked in one call, the .pr holds the recovery and `RetryCount`.

## Plan tests 1-15

1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 14: there, and they say what the plan says. 8 uses a callback's action where the plan says an option's call; both are "inside another action". 12: loop item missing (finding 3). 15: there, weak (finding 2).
I did not mutate the C#; the codeanalyzer did. The goals can't be mutated (a .pr is the builder's).

## Looked at and fine (run as built goals, formal steps)

- Null: a call's parameter, a loop's item (a parameter and in the same goal), a task: each gets its own list, the caller's stays null. `foreach` over null runs nothing. `%user.cart%` null takes an add. `add … At=0` on a null. `remove` and `count` on a null refused.
- Unchanged: empty text, 0 and false refuse `add`; an empty list takes it; a member write on an empty text is as before.
- Events on the set of a null: refusing leaves the null; cancelling leaves the null; an after-event that changes the variable gives `["event","a"]`, the same as a variable never set.
- `!app.basket`: add, remove, sort written back, reverse, set all end and land; add on a null or never-set `!app` name starts a list.
- Warnings: warned for a plain miss, a miss in a folder, another file's private goal, a folder's name, `..`, and inside `on.event`, `if`, `foreach`, a recovery, a parallel call, a test file, a sibling call in a folder, the app's own `/system/` goal. Not warned for a private goal (any case), a goal in a folder, an os goal, the app's `/system/` goal, `%name%`, a pattern, `Other.goal`, `X.test`. I ran the calls for a sample of both kinds: the warned ones fail, the others run.

## Notes, older than the branch or already recorded

- `set %!app.stock.apple% = 2` on a null `!app.stock` is refused, naming `%Value%`; the parent says the same (run).
- `set %user.stock.apple% = 2` with a null member `stock` is refused (`CannotSetChild`); with no member, `VariableNotFound`. A write two levels down, as the plan leaves it.
- A setup goal's missing call isn't warned (in the backlog).

## Not run

- Nothing live (no key).
- No coverage report.

## Rerun at 323872e1a: PASS

The four findings are closed. This covers code up to 323872e1a; the branch's later commits (57c2062e9) are plan decisions 20-22, whose code, with 19's, has not arrived and is not covered.

| Finding | Now |
|---|---|
| 1. Decider down in `Confirm` | Both probes (number, action): writer asked once, the build ends with the decider's `HttpError`, no .pr. `Compile` sends only `StepsRefused` to `FixSteps`. |
| 2. Test 15 passes with `remove` | 47a2962a6: `exists` asserted after each clear; the `remove` variant fails there (run). |
| 3. Loop item | `ANullALoopIsAt_IsBornOnTheItem_TheRowsStayNull`. |
| 4. Whole build with a yes | `AConfirmedAnswer_IsSaved_TheWriterAskedOnce`. |

Gate, the changed projects (Gate configuration, analyzers on):

| Project | run / failed / skipped |
|---|---|
| Modules | 1949 / 1 / 6 |
| Data | 963 / 0 / 7 |
| Wire | 694 / 0 / 5 |
| Runtime | 1497 / 0 / 6 |
| plang | 336: 335 pass, 1 skipped, 0 stale |

The one red is `ATeachingFileThatCantBeRead…` (root). Types and Generator were not rerun: no test or source of theirs changed.

One small note: in `ADeciderDownWhileItConfirmsTheRetry_EndsTheBuild_NoStepSavedEmpty` the "no step saved empty" loop runs zero times, since no .pr is written. The failure and the two writer calls are asserted; if "nothing saved" is what is meant, `Assert(Steps()).IsNull()` says it.

## Short run for 19 and 21-24: FAIL (small)

Code de314bf4c (tested at ffea5e628), then the coder's two tests at 43101e169.

### 1. A `sort` in a `foreach` step replaces the list with the loop's result

```
variable.set(Name=%people%, Value=[3, 1, 2])
loop.foreach(Collection=[1, 2], Item=%i%); list.query(List=%people%, Query={order: {}})
output.write(Data=%people%)          → {"count":2,"complete":true}
```

The write-back `variable.set` lands after the query and is run as the loop's own answer (as a trailing `write to` of a loop is), so the list is lost. Builds clean, no warning. The same for the item (`foreach %lists% as %l%`, sort `%l%`).

| | parent 0ea52f1b5 | branch |
|---|---|---|
| top of the step | `{"count":2,…}` | `{"count":2,…}` (old) |
| inside `if %x%, …` | `[3,1,2]`, left alone | `{"count":2,…}` (new with 22) |

Run with formal steps (`probe/loop`); what the builder writes for "foreach …, sort …" was not seen. Decision 22 says the write-back happens wherever in the step the query runs; in a loop's step it doesn't, and the list is destroyed.

### 2. `sort %!app.basket%` now does nothing, with nothing said

The answer is in `%!data%`, the list stays `[3,1,2]`. `add`, `remove` and `reverse` change the same name (first run). The parent refused the step (`NoWriteBackTarget`, a `!` name). 21 leaves alone what isn't the program's own; whether an app's variable is, is yours to say.

### Held (built and run)

- 19: decider down during the retry (`TesterRetryDownProbe.cs.txt`): step 1 saved, step 0 `StepUnconfirmed` with the cause, the build `StepsBroken`, the goal then refuses to start. The reworked test's loop runs: it asserts both steps by index.
- 21: `sort [3, 1, 2]` then a step reading `%!data%`; `%nest.first()%` writes nothing back.
- 22, 24: `%people%` written back in a step, an `if` body, an `else` body (not when false), a recovery, and when another action's answer is kept (`total` right); left alone when the step names another place, inside the body, inside the recovery, after the clause, and for an `if` inside a recovery. `%user.cart%` and `%lists[1]%` written back.
- A called goal: a sorted parameter leaves the caller's list; `%!data%` after a call that sorts a written list holds it.
- 23: a set after an `if` is refused (`probe/after-if`); the retry is the C# test's.

### Gate, changed projects (Gate configuration)

Modules 1957 / 1 / 6, Data 963 / 0 / 7, Wire 694 / 0 / 5, Runtime 1503 / 0 / 6 (run / failed / skipped); plang 336: 335 pass, 1 skipped, 0 stale. The one red is `ATeachingFileThatCantBeRead…` (root). `ItsKey_TakesOneDigest…` was green. At 43101e169: `MatchTests` 67 / 0, `CacheWrapTests` 90 / 0.

### Older than the branch

Two lists in one text fail: `"%a% and %b%"` with two lists is `MaterializeFailed: failed to read %Data% as text`, on the parent too (run).

## Short run for 25-27: PASS

Code 22cc4770a (tested at 3b2d9de7d). Findings 5 and 6 (the loop, `!app.basket`) are closed.

### Held (built and run, formal steps; `probe/loops`, `probe/par`)

- A sort in a loop's step is written back: at the top, on the item, a loop inside an `if`, an `if` inside a loop, `if`/`else` in a loop, a nested loop (the inner body ran 10,20,10,20), with a clause on the sort, with `write to %people%`.
- `in parallel`: each item sorts and sees its own copy (`[1,2,3]` in both); the caller's `%people%` stays, as with any write in a task. An app's list is written through.
- `!app.basket`: written back at the top, in an `if`, in a loop, in a recovery, in parallel; a member (`%!app.shop.cart%`) too; left alone when the step names another place.

### Changed projects (Gate configuration)

Modules 1978 / 1 / 6, Data 963 / 0 / 7, Wire 694 / 0 / 5, Runtime 1504 / 0 / 6 (run / failed / skipped); plang 336: 335 pass, 1 skipped, 0 stale. The one red is `ATeachingFileThatCantBeRead…` (root). No new red name.

### Not blocking, for the architect

1. **A query of one of plang's own read-only lists with no destination now fails at run** (from 26). `where %!app.type.list% …` or `sort %!app.goal.list% …` builds clean and ends `CannotSetChild`; `%!error.list%` in a recovery ends `'error.list' is read-only`, so the recovery fails. The step's own `on error` doesn't catch the write-back. The next step can't read `%!data%`. The parent refused these at build.
2. **`foreach …, sort %people%, write to %sorted%` loses the sort.** `%sorted%` is the loop's `{count, complete}` (25) and `%people%` stays unsorted: `Route` sees the next action read `%!data%`, but that keep is the loop's and takes no item's answer. Older than the branch (read, not run on the parent).

### Older than the branch

`task.wait(Task=%job%)` after a step whose last action answers a list (`loop …, list.query …`) crashes the build: `InvalidCastException: cannot lower a List<Object> into app.task`. The same on the parent (run).

## 28 and 29 as built goals: held (at 687e919d9, Debug)

- `add` on `%identity%`, a member `set` and a member `add`: `VariableNotWritable`, "'identity' is plang's own and holds nothing here" (`probe/nulls`). A plain `set %identity% = "mine"` is taken.
- The program's own null: `add` makes `["x"]`, a member `set` makes `{"name":"a"}`, `set` replaces it; `add` to a never set name too.
- A `before` set event that nulls `%cart%` again: `add` ends `WriteUndone` after 1,000 tries, caught by `on error` (`probe/undone`).

## Last gate: PASS (`./dev.sh full` at a1e4d241e, parent runtime2 0ea52f1b5)

| Project | Branch: run / failed / skipped | Parent |
|---|---|---|
| Modules | 1989 / 1 / 6 | 1929 / 1 / 6 |
| Types | 1096 / 0 / 4 | 1096 / 0 / 4 |
| Wire | 694 / 0 / 5 | 692 / 0 / 5 |
| Data | 971 / 0 / 7 | 938 / 0 / 7 |
| Generator | 195 / 0 / 4 | 195 / 0 / 4 |
| Runtime | 1504 / 0 / 6 | 1479 / 0 / 6 |
| plang | 336: 335 pass, 1 skipped, 0 stale | 335: 334 pass, 1 skipped |

The one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, is red on the parent (root). No new red name. Neither load flake showed, though other bots' builds brought the load from 3 to 17 during the run. The tree was clean after.
