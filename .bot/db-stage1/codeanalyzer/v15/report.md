# db-stage1, run 5: review (v15)

**Verdict: NEEDS WORK. FAIL, fix: coder.** One small fix (1). Code judged: `4321eff3f` (coder `4d6fc8c89`, builder
`4321eff3f`), diff from `2e22711a3`.

The run is well built: `code/sqlite/this.cs` has one way to read, one to write and one to change the schema, and the
`Setup` check, the transaction, the check of the marks and the warnings are each written once. No locked type changed; the
surface golden adds only the seven actions and `Row`, `Field`, `Optional`, all in the brief. 23 is left out as the brief
allowed. The builder's part is right; nothing for the builder.

## To fix

### 1. A `Field` entry the SQL doesn't name is dropped without a word

`PLang/app/module/db/row/list/this.cs:37-48`, `code/sqlite/statement/this.cs` `Bind`. Binding walks the SQL's names only,
so a key of `Field` that is no `@name` is never read.

Probed:
```
Sql="update users set name = @name", Row={"nm": "z"}, Field={"name": "nm", "email": "nm"}
-> Success, 2 rows; email is not written, nothing said
```

For a list it is data lost: the writer puts `price` in `Field`, leaves the column out of the SQL, and every row is saved
without it. `FieldTwice`, `FieldMissing` and `FieldRefused` already refuse the other wrong shapes of `Field`.

**Fix:** once the statement is prepared (`connection/this.cs`, the rows `Run`, beside `write.Refused`), refuse a `Field`
name the statement doesn't have (`statement.Has`), also for an empty list. A test seen red first.

`Value` has the same silence (an unused key is ignored), and there it can hide a dropped `where`: `delete from users` with
`Value={"id": …}` takes every row. Refusing it too would also refuse a whole `%dict%` handed as `Value` with more keys
than the SQL uses, so that one is the architect's call.

## Smaller, fix in the same pass

2. **Creative names.** `connection/this.cs`: `id.@this next` is the id counter (`id`, and the local `object? id` is the
   row's). `code/sqlite/this.cs:122`: `Field: var property` holds `Field` (`field`).
3. **Stray helper, re-derived.** `row/list/this.cs` `Path(Code)` glues the hops back into the text the constructor already
   had. Keep the text beside the code.
4. **Fork.** `object? id` is a `data` or a `long`: `statement.Bind` asks `id is data.@this`, and `connection` does
   `(id as data.@this)?.Peek() ?? id`.
5. **Written twice.** `Create` and `Alter` each build the empty database in memory (three lines each).

## For the architect (not the coder's unless decided)

- **A. No list sees `or replace`.** SQLite asks nothing about the rows a REPLACE conflict deletes. Probed: `update or
  replace users set email='a@x' where name='b'` under `db.update` and under `db.execute` deletes the other row and answers
  1. `insert or replace` does the same under `db.insert` and `db.upsert`. A table made with `unique on conflict replace`
  does it to a plain `insert`. Rule 2 says no list lets an action write what isn't its own; this is where the lists can't
  hold it. Security tracks the `insert` case (low 6); `update` is wider. A cheap guard for `upsert` alone: a real upsert
  asks about an update at prepare, an `insert or replace` doesn't.
- **B. 137 holds only when each list is read once.** The rule counts reads, not which list was read. Both probed, both
  answer 0 and say nothing: `name in (json_each(@x)) and name in (json_each(@x)) and email in (@y)`; and `id in (@ids) and
  exists(select 1 from json_each(users.tags))`, where the read of a json column counts for `@ids`. This is the rule the
  brief gave; the authorizer can't say which list a read is of.
- **C. "Has fields" is asked as `!IsSequence && Rows(context) != null`** (`row/list/this.cs`, the constructor and
  `Field`). It is a dict test in two questions (105). A member on `item` would be the answer, and that is locked core.

## OBP

**1a:** nothing beyond 2 to 5. The action → source → provider → database forwarding is run 4's designed door. A list's
failing row is its own `Error` with the cause in `list`, as the error rule asks.

**1b, each smell:** glued name no · creative name **yes (2)** · naked collection no · middleman no · cross-file lock no ·
stored twice no · split lifecycle no (foreign keys go off and on in `handle`) · flat copy no · raw hand-off no · stray
helper **yes (3)** · broken seal no · opened box no · clr leak no (`Clr<object>` is at the SQLite bind) · late stamp no ·
envelope no · fork **yes (4)** · eager placement no · second answer **yes (C)** · verb+noun no. Return early: clean.
`obp-cleanup.md` has no db entry.

**Simplification, not asked for:** `Change` hands its work five parameters, and `write.update` with its `allow.update` is
made anew each step where the other writers are fields.

**Comments:** present tense, no history.

## Deletion test

No mutations of mine: the coder's gate lists nine breaks with their reds, and breaking each point is the tester's part.

## Probes

A temporary `ZzProbeTests.cs` (deleted, nothing committed). Also seen right: an unset `%x%` as `Row` with no `Field` stops
the step; `name=!app` as a field is refused; a field with a method that doesn't exist is an error; an `upsert` with no `on
conflict` stops with `ValueExists`.

## Bench

planghost (i5-11300H, 8 cpus), rows in `Tools/Bench/record.md`. New part `list` (`mode/db/list/`), with a table of its
own, so the older rows are measured as before.

| | plang | SQLite alone | per row |
|---|---|---|---|
| `update`, a step | 51.7 to 53.3 µs, 23.8 KB | 2.3 µs | |
| 10,000 rows in one step | 74 to 77 ms, 42.1 MB | 7.2 to 8.1 ms | 7.5 µs, 4.3 KB |
| the same, two foreign keys, two fields more | 104 to 108 ms, 62 MB | 8.9 to 9.9 ms | 10.5 µs, 6.3 KB |

A list is 12x the speed of the loop of insert steps (940 ms, 419 MB). This agrees with the coder's parts.

Against my first rows (`2e22711a3`):

- **Insert, a step:** 84.3 to 86.6 µs against 81.7 to 83.9; bytes down (40.7 against 41.0 KB). **Loop:** 938 to 950 ms
  against 906 to 918. About 3% up, inside the bands (±4 µs, ±30 ms). I didn't run A B A B against run 4's binary, and
  call it no finding; if the next run adds to it, it is worth that.
- **Connection insert:** one row read 12.4 µs; three reruns 9.7 to 10.2. Noise.
- **`select` by id, `select *`, request apps, held memory, starts, table:** as before.
- **Root birth:** 2,229 KB (+34 on 2,195), **root request** 3,689 KB (+23). Outside the band, and it is the seven actions
  (139). Sub app birth and sub request: unchanged.

Not run: `build`, `sweep`, `ptest` (the coder's gate has the one full run; the builder ran `plang --test` after it).
