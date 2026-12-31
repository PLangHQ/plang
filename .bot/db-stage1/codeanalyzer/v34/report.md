# v34: run 10

Code `6339f6f81`, against `9eab2335b`. **NEEDS WORK → coder.** One finding blocks; two small ones go in the same round.

## Findings

### 1. Pattern 11, "ready before it's used": readiness is kept on an object the apps share (blocks)

`PLang/app/module/db/code/Sqlite.cs:154,162,189,216-236`, `code/sqlite/this.cs:86-88`.

`database.IsReady` means "all of **its setup** has run on it". The database is shared by every app made from the one that
owns the provider, found by its file. The setup is the asking app's `source.Setup`. So the first app's answer is given to
the next: `Ready` is skipped, and a step the second app's setup goal has added never runs. CLAUDE.md "A run never writes
an object its app shares" allows a shared cache only when it gives every app the same answer, and this one doesn't.

- **Seen:** `plan/db/module/db/setup/AStepAddedBetween` is red on HEAD (`SqlInvalid`, `Check.goal:4`). Brief point 15
  says all green.
- **Cause confirmed** (announced mutation, reverted): with `database.IsReady = true` taken out of `Ready`, the 6 setup
  tests are 6 of 6 green. The builder's reading was right.
- **What is lost:** an added step that alters a table fails loudly later. One that only writes rows (`insert`, `update`)
  is skipped without a word.
- **Fix:** what is remembered is that *this setup* was found done on this database (keyed by the source, or by the setup
  goal, on the database). What it must not cost: `IsReady` is asked by every db step, so it stays one lookup, with no
  `Mark` read and no walk of the setup goal once it is known. The lent connection (`this.cs:190`) stays ready.
- If the architect puts this with "two apps on one folder" (`start.md:117`, the web server), the test has to change
  instead. I'd fix it: it is the database's own memory, no core, and the test is the plan's.

### 2. `TextNotSaid` warns about a text the step does say (small, coder's)

`PLang/app/module/db/source/list/build/this.cs:476-478` compares the SQL's text with `step.Text` as written. For
`like '\%apple\%'` the SQL holds `%apple%`, so the build warns. Confirmed in `select/likeissqls/.build/start.pr`: step
`'\%apple\%'`, value `'%apple%'`. The `.pr` is right (the `\` is plang's escape, and SQL's `like` would read a kept one
as a character). The handoff expected it kept, and that was wrong. Fix: compare with the step's text with `\%` read as `%`.

### 3. The new setup test leaves built files behind on every run (small, coder's)

`test/plan/db/module/db/setup/AStepAddedBetween.test.goal`: each run makes `running/<trace id>/`, gitignored, and only its
`start.pr` is removed, and only when the first `run app` got that far. `setup.pr`, `usertables.pr` and `check.pr` stay.
`BuiltGoalWalkTests` walks `test/`, so by reading a stale copy turns it red on that machine when an action's option next
changes. Fix: delete `%running%/.build` at the end of the test, or have the walk leave `running/` out.

### 4. Nothing fails when the writer loses the db teaching (small, coder's)

`os/system/builder/llm/templates/properties.template:141-157` is the only door from `module.notes.md` to the writer. No
C# test names `## Every db action`, and the plang tests run stored `.pr` files, so the block can be deleted and all is
green. One assert beside `PickListTests`' render of this template would hold it.

## The brief's points

| Point | Answer |
|---|---|
| 1: one question, one answer | Yes. The property, `Reopen` and the read by name are gone. `goal.IsCached(context)` is the one door. `Step.IsCached` and the list's stay, as told. `Invalid` answers another question (the test list's). Surface golden unmoved, so there was nothing to re-pin |
| 2: one refusal | Yes. `Said`, which the build and the run both ask, asks `IDatabase.Refused`; `StoreDenied` is the gate's own class; `Climbs` is asked by both `Find`s. The gate still stands behind at the run |
| `module.notes.md` against the ten | Nothing said twice that matters, nothing lost. `set.notes.md`'s second bullet half repeats the `Source` rule, from `db.set`'s side. The `@name`, never `%variable%` sentence still stands in several actions' `Sql` lines; older, and not in point 7's list |
| 4: bench | Below. Nothing grew since run 9 |

## For the architect

- **The builder's point 2 (a `Source` the step doesn't say).** Only teaching holds it (30 of 30). The retry can't simply
  be cut, since a writer that dropped a `Source` the step does say should get it back. A check that holds in any language:
  refuse a `Source` whose written parts aren't in the step's text. It isn't in the brief, so it is yours or security's to
  decide. A miss writes to the program's own database instead of a user's, without a word.
- **The bytes** (point 4) have their reason in `coder/v34/bytes.md`; it belongs in the branch's decisions. The "18 KB not
  found" reads as noise between runs: here the request grew 67 KB and the birth 66.

## Bench (planghost, `birth` and `request`, `DOTNET_TieredPGO=0`, load 2.74)

| | 95f9c3f1a (v19) | 9eab2335b (coder) | 6339f6f81 |
|---|---|---|---|
| Sub app's birth | 39 KB | - | 39 KB |
| Root app's birth | 2,244 to 2,253 KB, 10.35 ms | 2,311 KB | 2,310 KB, 10.70 ms |
| App in a server (request) | 207 to 209 KB | 210 KB | 210 KB |
| Root app (request) | 3,732 to 3,733 KB | 3,823 KB | 3,800 KB |
| Held MB 0 / 3k, in a server | 1.6 → 2.2 | - | 1.6 → 2.2, flat |

Row added to `Tools/Bench/record.md`.

## Passes on the rest

- `IsCached`: every sub-goal is still asked (`&=`); steps opened once are no longer cached, so no second warning.
- `build/setup/this.cs`: `IsSource` is the same expression as `source/list/build/this.cs:56`. Not worth a round.
- The `SetupChanged` message for `create data source` says what the coder's tests show.
- `decider.state.template` no longer takes module notes; `db`'s is the only one there is.

## Not run

No C# suite run by me: the coder's gate is on `e789758fd`, and the builder ran what it changed after it. I ran the 6 tests
of `plan/db/module/db/setup`, and the bench. My runs left three folders under `astepaddedbetween/running/` here; they hold
`.build` folders, so I didn't delete them (the middle one, from the mutation, still has its `start.pr`).
