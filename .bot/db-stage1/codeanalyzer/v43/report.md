# codeanalyzer v43: the third run of events on tables (coder v47)

Judged `dedf2d91dd` (code `3e178c14cc`), diff against `403ff92752`. **NEEDS WORK → coder.** Two small fixes, both in
module `db`. The guard itself holds.

## Findings, by pattern

### 1. Loaded by the first asker (eager placement): the replace question is answered for every row that goes

`code/sqlite/hook/this.cs:168`, `:185-188`

```csharp
case raw.SQLITE_DELETE when table.Guard(IsReplaced(table, database)) is { } moment:
```

`IsReplaced` runs before anyone knows the answer is wanted. `Guard` reads it only when `_isUpdateGuarded`. So a table
with only an `after delete` event, or only a `before delete`, pays for it on each row: `Act.First(...)` boxes an
enumerator, and the lambda in the other arm captures `table`, which C# allocates on entry to the method.

Measured (planghost, i5-11300H), a `delete from users` of 20,000 rows with an `after delete` event, four runs each:

| | bytes |
|---|---|
| HEAD | 9,214,672 to 9,224,192 |
| the call skipped for this case (temporary edit, reverted) | 8,092,848 to 8,096,992 |

That is 56 bytes a row, 14% of the step, for a question nobody asked. It is new in this run.

**Fix:** ask only when the table guards an update (`_isDeleteGuarded ? "delete" : _isUpdateGuarded && ...`), so the table
asks and the hook doesn't hand it an answer. Better still, "is the statement's first write a delete" and "does a trigger
write this table" don't change from row to row, so both can be worked out once. What it must not cost: the ten
replace cases in `EventTests` stay stopped.

With the same change `Guard` could answer the `Error` itself. Today it returns a moment's name that the hook compares
twice (`:171-173`). That part is optional.

### 2. Naked collection: the statement's tables are filled from outside (older on this branch, `c9a4a33c1`)

`code/sqlite/statement/this.cs` (`Table`, `_table`), `code/sqlite/connection/this.cs:63-66`

```csharp
if (!statement.Table.TryGetValue(name, out var table))
{
    var its = await schema.Table(name);
    statement.Table[name] = table = (its, new(its, type));
}
```

A `Dictionary` is handed out, and its "asked for once" rule lives in the caller. I passed it in v41 and v42. The file is
touched again, so it is fixed here: one member on the statement (or a type of its own) that is asked by name and loads on
the first ask.

## The new guard: no way round found

Probes, in a temporary test file, deleted:

| way, with `before delete` and then `before update` | result |
|---|---|
| `without rowid`: `insert or replace`, `update or replace` | stopped |
| a second unique index, replaced by another id | stopped |
| `on delete set default` / `set null` into a column declared `unique on conflict replace` | SQLite aborts (`ValueExists`), nothing is replaced |

So the comment's claim that a foreign key puts nothing in another's place holds.

## Notes, not blocking

- The documented case that stops too much is a little wider than said. A file's trigger that only **updates** `visit`,
  in a statement whose foreign key deletes `visit` rows, also reads as a replace (`IsReplaced`, depth > 0). It takes a
  brought file and a `before update` on that table. Read from the code, not run.
- `IsRowid` (`schema/this.cs:58-59`) is also true for `id integer primary key desc`, which SQLite's documentation says
  is no alias of the rowid. There `set rowid =` runs the `before update` of `id`, which errs on the side of running. Not
  run.
- `schema.Table` now asks four questions of the same table. One `pragma_table_xinfo` row answers all of them.
- Finding 25 is left with its reason. That is for security to accept or not.

## Passes and smells

- OBP 1a: no addition to a locked surface (module `db` only).
- Smells on the six touched files: eager placement (1), naked collection (2). Glued name, creative name, middleman,
  cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper, broken seal, opened box, clr
  leak, late stamp, envelope, fork, second answer, verb+noun: none new.
- Root cause: the fix asks SQLite how far in a row goes and reads nothing from the step's words. No symptom patch.
- Deletion test: both arms of `IsReplaced` and `Written` have tests that fail without them (by reading the tests; the
  coder saw ten red before the fix).

## Run

- `EventTests`: 174, none red.
- I did not run the full sweep: the coder's gate is on `3e178c14cc`, and only `.bot/` changed after it.
- Bench, db part (planghost, load 2.99 at start), against v40's row on the same machine: bytes the same with nobody
  listening (insert 38.8 KB, no `Value` 5.3 KB, written 20.2 KB, one by id 14.8 KB, loop 401.6 MB). Times within what
  the earlier rows of today spread over. No changed line is reached without an event: `Write` and `Read` make no hook.
  The row is in `Tools/Bench/record.md`.
