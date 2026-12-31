# codeanalyzer v20: db-stage1 run 7, data sources in a running program

**Verdict: FAIL (NEEDS WORK)**
**Next bot: coder** (finding 2 wants the architect's choice first)

Code judged: `fc918dceb` (production `a270da138`), diff from `34c4702d1`. Read whole: `module/db/source/`, `code/Sqlite.cs`,
`code/sqlite/` (database, connection, handle, pool, folder, mediums, answer), `goal/setup/`, `call/this.cs`. `Tools/ObpScan`
was not run. The C# sweep and `plang --test` were not re-run (the coder's gate is on this code). Findings 1, 2 and 6 were
run in a throwaway C# test, since removed.

## Findings

### 1. An event's goal writes into another user's database (pattern 12, one question one answer)
`module/db/source/list/this.cs:189` and `:226-241`.

`Said(...)` doesn't ask which data source the step used. It reads the step's `Source` words again and fills the variable
with what it holds **now**, from inside the event's goal. Run, both cases with `%user.id%` = 1:

| Case | users/1's log | users/2's log |
|---|---|---|
| one step: `insert ... in data source users/%user.id%`, then `%user%` becomes user 2; an event after the step inserts | empty | `event` |
| the event's goal sets `%user%` to 2 itself, then inserts, naming no data source | empty | `event` |

Both succeed with no error. A `select ... in data source users/%user.id%, write to %user%` with a logging event is enough.

It goes against brief 15 ("an event's goal is on the data source of the step it ran for") and decisions 63 and 69. The
coder's summary lists it as settled ("finds a name with a variable by what the variable holds when the event's goal asks").
`set data source` doesn't have the fault, since it keeps the values.

**Fix:** resolve a step's name once per run of the step, keep the resolved data source on that step's frame (`SetItem`, no
new member), and have `Said` read it. Whoever asks first resolves it: the action, or an event before it. A step that names
no data source must store nothing and cost nothing. The brief says nothing is put on a frame but by `set` and the setup's
run, so the architect has to allow this third one. The test is the two rows above.

### 2. `Setup` fails from the second start on
`module/db/source/list/this.cs:245-258` (`IsMarked`), `goal/setup/this.cs:116`.

```
Setup
- create data source users/%user.id%, setup goal UserTables
- set %user.id% = 1
- insert into log, line="seed" in data source users/%user.id%
```

First start: ok. Second start: `VariableNotFound: Variable %user% is not set`, and so at every start after. The `set` is
marked and skipped, so `IsMarked` can't name the database that holds the insert's mark, answers "not marked", and the step
runs again with no variable. The app no longer starts.

**Choices:** (a) a variable in a data source's name is refused in a step of `Setup` (run time now, build in run 8);
(b) such a step's mark is kept in the app's store, not saved together with its row. **I'd take (a):** `users/5` can be
written out. It changes what a developer may write, so it is the architect's.

### 3. A step on `data` costs about 3 us more (brief 9: "what a step on it costs stays what it was")
A B A B (three pairs, load 1.0 to 1.2, planghost, `TieredPGO` off). A is `34c4702d1`, B is `fc918dceb`.

| Step on `data` | A | B |
|---|---|---|
| select one | 36.0 / 36.5 / 35.7 us | 39.6 / 39.2 / 38.6 us |
| insert | 84.2 / 84.1 / 84.6 us | 87.1 / 87.9 / 90.2 us |
| `novalue` | 19.5 / 19.6 / 19.5 us, 5.8 KB | 21.4 / 20.6 / 20.6 us, 5.9 KB |
| 10,000 inserts in a loop | 932 / 927 / 935 ms | 953 / 961 / 959 ms |

Bytes are the same but for about 0.1 KB. The pairs don't overlap. I did not split it into its parts. The candidates are
what is new on every step: `Do<T>`, `Of(context)`'s walk, `call.Scope` (an iterator over the frames, `list/this.cs:306`),
`Read`/`Write`'s wrapper, `Enter`/`Leave`. Each part goes, or has its reason in the branch's decisions.

### 4. Two readings of "which data source does this step say" (pattern 12)
`list/this.cs:226-241` (`Said`/`Says`) takes the last db action that says one; `:247-248` (`IsMarked`) takes the last db
action, and only if it says one. Both ask by `Module.Name == "db"` and `Name != "set"`. One member, on the step or the
action, with the type asked as `this.Build.cs:101` does (`ISql`). Finding 1's fix is the place to do it.

### 5. A name said in the step is rebuilt at every step
Measured: `in data source users/%user.id%` costs 68 us, 20.2 KB against 48 us, 15.1 KB for `data` (select one: 44 us,
15.3 KB against 28 us, 10.2 KB). Set above, it is 50 us, 15.4 KB. Each such step makes a new `Source`, so `_found` misses,
a `folder` and its paths are built (`Sqlite.cs:210-214`), and `_found.AddOrUpdate` adds a weak-table entry that no later
step reads (`:230`). Not blocking (nothing to compare with). A fix must cost `data` nothing.

### 6. For the architect: a data source can't be widened or removed
`create data source shop/main`, later changed to `shop/%region%`: every start stops with `DataSourceTwice`, naming the old
row. This follows brief 3, but nothing removes a row, and deleting `.data` takes the app's data with it. Backlog.

### Small
- `list/this.cs:324`: `_fit.WaitAsync` and `Fits` can throw `OperationCanceledException` out of `Do`. `Sqlite.Read`/`Write`
  answer `GoalError.Cancelled()`.
- `source/set/list/this.cs:71-80`: not return-early. `if (raw is not list rows) return Refused();`, then the loop.
- `Sqlite.cs:165`: for a data source with no setup goal (`data`, somebody else's), `database.Mark` still queries before
  `IsDone` answers true. Guard on `source.Setup == null`.
- `list/this.cs`: `Said` names two unlike things (`:158` a name from a property, `:226` a property from a frame) and `Of` has
  four shapes. `await Of(Said(said.Data(context).As<Name>()), context)` is hard to read.
- `goal/setup/IMark.cs`: `public`, though everything that uses it is internal.
- `Tools/Bench/run.sh` writes no rows for the new `source` part. I added the table to `record.md` by hand.

## Who knows what
- The data source knows no SQLite: **yes**.
- The provider knows no goals: **yes** for the setup run (`source.Start`). `Schema(goal, …)` is from run 6.
- `call` knows no data sources: **yes**.
- No timer, no list filled at start: **yes**. On a frame: `set`, the setup's run, and the connection with rows left (from
  before).
- No new "dict, list or table?" (105): **yes**.
- Where the list lives (`app.goal.list.Setup.source`): internal, reasoned in the summary. Every db action reaches it by four
  hops, and a build checks any step's SQL through `.data`. Fine for this run; run 8 has to judge by the step's own.

## Locked surface
| Added, not private and not an override | Ingi's yes |
|---|---|
| `call`: none (`Items` and `property`'s store are private) | not needed |
| `app`: none | not needed |
| actions `db.source`, `db.set` | decision 40 |
| `Source` on the ten other db actions | decision 96 |
| types `db.name`, `db.set`, `db.source` (the module's own) | 41, 96 |

`formal/reader.cs` gained a catch (behaviour, no surface).

## Bench
Parts `db` and `request`; rows are in `record.md` (load 1.8 to 2.6).
- `request` root: 16.05 ms, 3744 KB. A B A B: 15.81 / 15.90 / 15.84 ms against 15.99 / 16.11 / 16.02 ms, inside the ±1 ms
  band; 3731 to 3733 KB against 3736 to 3745 KB.
- App starts: `setupafter` A 19.7 / 21.1 / 19.0 ms, B 19.7 / 20.7 / 23.7 ms. **Not settled as a difference**; bytes are the
  same or lower in B. The coder's "one or two ms" doesn't show in two of three pairs.
- Request apps on the database: 713 us, 245.8 KB, as run 6's rows. Held memory reads 3.3 → 4.6 → 5.9 → 7.1 MB, the same as
  every row since v16. The 300 s rest was not run (the settings store is untouched).
- A user's database (first rows): first read 1.6 to 1.7 ms, first write 5.4 ms, an open one 16 KB + 177 KB and 3 files, a
  step on a closed one 2.6 ms.

## For security (by reading, not run)
- A read for a user nobody has written for runs the setup goal in memory, but events on its steps run for real, at every
  such read.
- A task left running by such a passing setup finds the real database once the passing one is closed (`Sqlite.cs:191-194`),
  and a write from it would make the user's file.
