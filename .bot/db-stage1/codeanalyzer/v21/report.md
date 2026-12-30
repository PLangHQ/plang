# codeanalyzer v21: db-stage1 run 7, after v20

**Verdict: FAIL (NEEDS WORK)**
**Next bot: coder**, after the architect picks what a before-event is on (finding 1)

Code judged: `24be3a3cb` (production `10df24512`), diff from `9c685925a`. Findings 1 and 2 were run in a throwaway C# test,
since removed. The C# sweep and `plang --test` were not re-run (the coder's gate is on this code). `Tools/ObpScan` not run.

## v20's findings

| v20 | Now |
|---|---|
| 1. An event's goal writes in another user's database | Fixed for events after a step. **The fix opens finding 1 below** |
| 2. `Setup` fails from the second start | Fixed (mark also in the app's store). See 3 below |
| 3. A step on `data` 3 us slower | 2 us now by my pairs, inside the band. Below, under Bench |
| 4. What a step says read in two places | Fixed: `Says(step)` |
| 5. A name in the step rebuilt each step | Fixed: the last one is kept. Insert 68 → 54 us, select 44 → 34 us |
| 6. A data source can't be removed | Backlog |
| Small | Fixed |

## Findings

### 1. A before-event decides which database the step writes to (blocking)
`module/db/source/list/this.cs:171-198` (`Said`, `Came`).

An event that asks before the action has run reads the name's variables then, and lays the answer on the step's frame. The
action takes that answer. So anything in the step that sets the variable after the event is not seen.

Step: `set %user% = user 2, insert into orders in data source users/%user.id%`, with `%user%` = user 1 before it. The event
is a goal that only inserts into `log` and names no data source.

| Event bound | The order lands in |
|---|---|
| none | users/2 (right) |
| before each step | **users/1**, success |
| before each action | **users/1**, success |
| before each step, `%user%` unset before the step | the step fails `VariableNotFound` (without the event it succeeds) |

A logging event changes where a program's rows go. An after-action event on an earlier action of the step goes through the
same path (by reading).

**This is my fault in part:** v20 proposed "whoever asks first resolves it: the action, or an event before it". The first
half is right, the second is not.

**Root:** `Came` writes what only the step's action may decide (pattern 10, one door; pattern 11, asked before its time).

**Fix:** only the action lays `said` (from `Do`). `Came` reads what is laid; when nothing is, it resolves for the event
alone and stores nothing. The two v20 cases stay fixed, since there the action has run. What follows, for the architect:
- A before-event whose goal changes the variable is on the old database and the step on the new one, which is what the
  program then says. `AnEventsGoalBeforeTheStep_AndTheStep_AreOnOneDataSource` asserts the opposite and changes.
- A before-event when the name can't be told yet: it is on what holds where the step stands (as a loop's step is), or it
  fails as today. I'd take the first.

The test is the table above. The fix is by reading, not run.

### 2. A retried step keeps the database of its first try (for the architect)
`list/this.cs:176`. Run: an insert fails in `users/1`, `on error` (GoalFirst) calls a goal that sets `%user%` to user 2,
retry once. The retry goes to users/1 again; users/2 stays empty. The coder lists this as settled. It also comes from my v20
wording. Before v21 the retry read the name again. No row reaches a user nobody named, so it doesn't block, but it is what a
developer sees: keep it, or have a retry resolve anew. I'd keep it, and write it in the plan.

### 3. A `Setup` step with a variable in its name now runs once per app, not once per database (for the architect)
`goal/setup/this.cs:112-122`. By reading: `Has` asks the store by the step's words before it asks the database, so if the
name's value differs at a later start (say from `%!environment…%`), the step doesn't run for the new database. The coder's
note names the deleted database, not this. It is the choice I offered as (b); say yes to this part too, or take (a).

### Small
- `list/this.cs:167`: the record `said` beside the method `Said`, and `Came`: names for where a thing came from. Once
  finding 1 splits "the action decides" from "an event reads", name them by what they hold.
- `goal/setup/this.cs:122`: one line of about 250 characters.

## Who knows what
The data source knows no SQLite, the provider no goals, `call` no data sources: **yes**. No timer, no list filled at start:
**yes**. On a frame: `set`, the setup's run, the connection with rows left, and now `said`. The last needs the architect's
yes (coder's question 1); I'd give it, with finding 1's rule.

## Locked surface
`call/list`: `Scope` rewritten as a loop, no member added. `app`: nothing. v21 adds nothing to a locked surface.

## Bench
planghost (i5-11300H), `TieredPGO` off. Rows are in `Tools/Bench/record.md`; `run.sh` now writes the `source` row.

A B A B, three pairs, load 1.0 to 1.2. A is run 6 (`34c4702d1`), B is `24be3a3cb`:

| Step on `data` | A | B |
|---|---|---|
| select one | 35.8 / 36.4 / 35.4 us | 37.3 / 38.3 / 38.1 us |
| insert | 84.7 / 85.3 / 84.7 us | 86.6 / 85.6 / 87.3 us |
| no `Value` | 20.2 / 19.5 / 19.7 us | 22.2 / 20.2 / 20.8 us |
| loop, 10,000 | 942 / 943 / 927 ms | 956 / 976 / 950 ms |

Bytes are the same or lower. About 2 us on a select, of which the coder's parts tell 1 us. Inside the ±3 us band, so not
blocking; the brief says `data` costs what it did, so the architect should write it down as accepted.

- **Root request: 3746 KB, run 6 3722 KB, band ±3 KB.** +24 KB came with run 7 (3744 at v20) and no decision says why.
  My guess, not measured: the two new actions and three types read into the module registry at birth. The coder names the
  parts or takes them away.
- Request apps on the database: 715 us, 245.5 KB. Held 3.3 → 4.6 → 5.9 → 7.1 MB, as every row since v16.
- A user's database: first read 1.4 ms, first write 5.2 ms, a step on a closed one 2.6 ms, one open 16 KB + 177 KB and 3 files.

## Verdict: NEEDS WORK
Finding 1 is a row in the wrong user's database, with no error, caused by binding an event.
