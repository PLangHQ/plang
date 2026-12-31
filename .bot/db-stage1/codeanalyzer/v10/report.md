# codeanalyzer v10: db-stage1 run 4

**Judged:** 7136c74bf. **Verdict: NEEDS WORK (FAIL). Next: coder.** I found nothing for the builder to fix.

Two wrong results, both confirmed by a throwaway probe (removed), and a few names.

## Fix

Findings by pattern.

### A. One question, one answer: which file is the app's Setup

**`goal/this.cs:181` against `goal/setup/this.cs:51`.** `IsSetup` compares the path ignoring case; `Find` asks the disk for
`/Setup.goal` and `/setup/Setup.goal`. On Linux a program with **`Setup/Setup.goal`** (the folder name the code before
this run looked for) gets this:

- the start succeeds, Setup **never runs**, no database is made, nothing is said;
- by reading, the goal can't be called either, since `IsSetup` is true for it.

Probe: `/Setup/Setup.goal` with one `create`: `success=True database=False`. `/setup.goal` and `/setup/setup.goal` did run;
by reading, through the `.pr` fallback (`.build/setup.pr`), which skips the "isn't built" check.

Fix: `Find` and `IsSetup` give one answer. Either `Find` finds the file whatever its case, or the start stops and names
the spelling. Test first, on `Setup/Setup.goal`.

### B. The value answers: an insert that adds no row

**`module/db/code/sqlite/this.cs:92`.** `insert or ignore into users(id, name) values (@id, @name)` on a taken unique name
answers `success=True` and a **new id that no row has** (probe: `rows-with-it=0`). `%id%` then points at nothing, and in
`Setup` the step is marked. The list for `insert` lets `or ignore` through (SQLite asks it only about an insert). The
brief: "an `insert` answers the new row's id". With no new row there is none: ask SQLite how many rows changed, and answer
empty (as `return 1` with no row does). If the architect would rather stop the step, that is theirs; answering an id isn't.

### C. Names (boy scout, small)

1. **`goal/setup/this.cs:55`** `isBuilt = there.Count == 0` says the opposite of what it holds: it is true when **no
   .goal file** was found, and false for a built program that has its source. Name it for that (`hasNoSource`) and use it
   on line 57 too.
2. **Creative names** (CLAUDE.md "creative name"): `asker` for a context (`code/Sqlite.cs:43,48`, `medium/*.cs`), `there`
   for a database or a schema act (`code/Sqlite.cs:60,70`, `sqlite/this.cs:121`), `given`/`said` (`sqlite/this.cs:82,164`),
   the class `held` (`code/Sqlite.cs:80`).
3. **One name, two meanings** in `connection/handle`: `Begin(holder, isFull)` begins a transaction,
   `Begin(statement, answer)` notes an open answer; `End(connection)` throws the rows away, `End(statement)` marks them
   read. Rename one side of each.
4. **`ToString()` for a value's text** (`goal/setup/this.cs:37`, `sqlite/schema/this.cs:51`). These are plang's own keys
   and names, so no secret is in them, but the rule is "ask its letters".

## For the architect

- **Root app, outside its band** (±3 KB a request, ±25 KB a birth): request 3,611 → 3,665 KB and birth 2,147 → 2,195 KB
  since run 3; lowest on this branch 3,590 and 2,138. The coder says "probably" the new classes that `module.Discover`
  reflects at each root birth (backlog line 850). **I didn't break it down either,** and I found no decision of the branch
  that explains it. By CLAUDE.md that blocks the merge until one does, or `no-reflection` takes it back. The branch isn't
  merged after this run.
- **A list in a select is checked per statement, not per value** (`statement/this.cs:147`): with two lists,
  `a in (select value from json_each(@x)) and b in (@y)` passes, and `@y` finds nothing and says nothing. Read in the
  code, not run. The brief's point 12 is met as written.
- `db.create`'s warning drops what `WriteText` answers (`sqlite/this.cs:111`): a warning that can't be written is lost.

## What an action adds

Release, from the bench (planghost): from C# an insert is 4.0 us, 1.4 KB and a select of one row 4.5 us, 2.1 KB; as a step
73.1 us, 41.0 KB and 35.6 us, 15.9 KB.

**Insert** (the coder's parts, not measured again by me): the values' dict 41 us / 32.5 KB, the database 9 us / 3.7 KB,
action and step about 17 us and 3.7 KB, about 7 us not found.

**Select** (mine; a **Debug** test build, 200 steps a goal, so read the bytes as proportions, not against the row above):

| Step | Bytes |
|---|---|
| select, no value, no `write to` | 14.1 KB |
| the same with `write to` | 25.7 KB (+11.6, `variable.set`) |
| one value, a literal | 32.0 KB (+6.3, the dict) |
| one value, `%name%` | 38.6 KB (+6.6, filling it) |

So for a select with one variable, the values' dict is about half of the select itself (~13 of ~27 KB). It is the part
that dominates the insert too, and it is in the backlog. Times in Debug were too noisy to use.

## Bench

Rows added to `Tools/Bench/record.md` (`db birth request`, planghost, compared with this machine's rows).

| | run 3 | run 4 (coder, round 2) | this review |
|---|---|---|---|
| Sub birth / sub request | 41 / 211 KB | 39 / 209 KB | 39 / 210 KB |
| Root birth / root request | 2,147 / 3,611 KB | 2,194 / 3,660 KB | 2,195 / 3,665 KB |
| 10,000 inserts from C# | 11.4 MB | 13.2 MB | 13.2 MB |
| insert, a step | - | 75.1 us, 41.0 KB | 73.1 us, 41.0 KB |
| one by id, a step | - | 36.8 us, 15.9 KB | 35.6 us, 15.9 KB |
| 10,000 inserts, a step | - | 805 ms, 422 MB | 786 ms, 422 MB |

Held memory is flat (2.1 MB). The 1.8 MB more for 10,000 inserts from C# (about 190 bytes each) is, the coder says,
"probably the second async method"; the action doesn't go that way.

## OBP and the rest

- **`handle`, `connection`, `list`** grew instead of shrinking. The growth is the transaction, plang's own statement list,
  `synchronous`, the time limit and the wait for a connection. 112 did remove the many open answers. I found nothing to
  delete beyond names.
- **`call/this.cs` (locked):** no new member others can call. `SetItem` now keeps a concurrent dictionary and a frame
  disposes what lies on it; of what is laid there, only `connection` is disposable. A frame with nothing on it returns at
  once.
- **Surface golden:** `row.Count` and `table.Count` as C# members, the `.count` lines gone from both listings
  (decision 124), `app.module.db.setting`, the three actions.
- **Shape smells:** glued name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy,
  raw hand-off, stray helper, broken seal, clr leak, late stamp, envelope, fork, eager placement, verb+noun: none new that
  I'd report. Second answer: finding A.
- **Root cause:** nothing here is a symptom patch. `[Implied]` on `Sql` is the fix at the producer.
- **Builder:** the SQL in the built `.pr` files holds no `%var%` and no value's characters; every insert names `@id`.
- Not run by me: `./dev.sh full`, `plang --test`. Security's and the tester's parts are theirs.
