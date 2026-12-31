# security v17: run 10 (42800bea2)

**Verdict: pass. No critical or high. One medium, for the coder.**

Patterns: 20 is "a choice belongs on the element" (the step says which database, the answer doesn't). 21 is "one question,
one answer" (build and start).

## 1. Build against run for `create data source`

18 and 19 are **fixed**. Both go through `Said` for the store path, the path that is no file and the long name; both
`goal.list.Find`s ask `Climbs`. What hangs on the machine (a path outside the app, capitals, a link) is the run's, as
`build-checks.md` says.

**21, low, new (probed at the run; that the build takes it is by reading).** `create data source old, path data/old.sqlite`,
run once, renamed to `archive`: the new Setup builds, and the start answers `DataSourceTwice`, since the app keeps the row of
`old` and no step removes it. By reading, the same for a new name pattern that meets a kept one. Loud, nothing written. From
run 9. It also answers part of the brief's item 3: the new `SetupChanged` words say the old one "stays", not that it stops
the new one. For the backlog.

## 2. 20, medium: a `Source` the words don't say

Yes, a step can get one. `Validate(ISql)` takes `action.Source` and never looks at `step.Text`. Only `module.notes.md` stops
it. The builder's measure: 4 of 10 builds added `Source=data` after `DataSourceUnfit` before one sentence was added, 0 of 30
after. When it happens, an insert or delete goes to the program's own database with no error or warning.

Another user's database: the header the writer sees is `users/%user.id%`, which is the current user's. A literal (`users/5`)
matches that name too (`Name.Has`), so an invented one would be taken. That needs the llm to make up a value; I haven't
seen it.

**Fix:** refuse a `Source` whose name, as written, isn't in the text of a step that isn't formal. A few lines in
`source/list/build`, no core surface. It doesn't catch a name that is also a word of the step (`data`). A step that names its
data source only in other words would have to write the name.

This changes a build's refusals, so the architect may prefer the backlog; I'd take it now, since the failure is silent. It is
older than this run (run 9 brought `DataSourceUnfit`), and run 10 is where it was measured.

## 3. 13b, `ItAsksFirst`

Holds. The `.pr` has `db.remove` with no `ask` before it; `Yes` and `No` are the test's own input goals, and no setting turns
the question off. With no question, the `No` half deletes, and the asserts on `%stopped%` and `%kept%` fail.

## Also read

`IsCached` as one awaited member (it opens steps as the old read by name did); readiness per data source on a shared
database; `TextNotSaid` with `\%`; the new module notes against the per-action ones. Nothing.

## Checks

`BuildSourceTests`: 72, 0 failed. Semgrep: 28 findings, the same count as v16, none listed under `module/db`, `module/build`
or `goal`. The probe is removed. No full run or `plang --test`: the coder's gate covers them. Not run: mutations (the
tester's).
