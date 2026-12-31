# security v19: events on tables

Judged: 08506d104. Verdict: **FAIL** (one high), fix: coder. Builder v23 has nothing of its own to fix.

## Answers to point 9

**Can a `before delete` be gone round?** No way found. Each was run:

| way | result |
|---|---|
| `insert or replace`, `update or replace`, table declared `on conflict replace` | stopped, `DeleteGuarded` |
| replace of a parent row that cascades or sets null in a child | the child's `before delete` / `before update` ran |
| `insert or replace` in the goal of a `before delete` on the same table (v41 read it, hadn't run it) | stopped, `DeleteGuarded`, nothing changed |
| `%!app.type["db.table"].on.delete%`, `%!db.on.delete%` (would not be heard) | binding refused, `EventNotFound` |

A plain delete inside that goal isn't guarded: an event doesn't run inside itself (the plan's).

**Can a `before update` be gone round?** Yes, see 23 and 24.

**Can one user's rows reach another's event?** No way found (read, plus the existing
`AnEventWithNoDataSource_IsHandedOnlyTheRowsOfTheDatabaseThatWasWritten`). The data source is resolved before the
before events run, the hook is made per step and set on that step's connection only while its statement is prepared
and run, and the event's `item` names the data source as Setup writes it.

**Huge values, invalid text.** A value is at most 100 MB (`ValueLimit`), the kept rows 256 MB, checked after each row
is read (so one row may go over by its own size before the stop). Anything thrown in `Told` is caught and stops the
statement. Invalid UTF-8 doesn't throw; it has finding 25.

## 23 (high): `insert or replace` goes past a `before update`

The guard in `hook/this.cs` (`Keep`, `IsGuarded`) is only for `before delete`. A replace is no `SQLITE_UPDATE`, so with
a `before update` bound (and none before delete) it rewrites the row: no event, no error.

```plang
- before name in users is updated, call CheckName
- execute "insert or replace into users(id, name) values (1, 'Bjorn')"   / CheckName never runs, the row is Bjorn
```

Run, all `success`, event silent: table-wide `before update` with `insert or replace` (also as a `db.insert` step);
column `before update` with `replace into`. The plan says a `before` event guards "every way the app has to do it".
Teaching tells the builder never to write `or replace` and `db.upsert` refuses it, but `db.insert` and `db.execute` run it,
and a sub app's goals run under events its maker bound.

The `after name in users is updated` event is silent too (run): the row is told of as inserted. That is the
architect's to decide; a guard is not.

**Proposed fix** (module `db`, no locked surface): a row SQLite deletes to make room, on a table with a `before update`
(the table's or a column's), stops the step as for delete. It must not stop a real `delete`. Note that
`Touch.Delete == null` alone is not enough to tell the two apart: a table with a cascading key to itself has a delete
in what SQLite asks about for `insert or replace`. Test that shape, and that `insert or replace` of a new row and a
plain delete still go through.

## 24 (low): `set rowid =` goes past a `before update` of the column `id`

SQLite names the column `ROWID` for `rowid`, `_rowid_` and `oid`, so `column["ROWID"]` is asked, not `id`.
`update users set rowid = 9` changed the id with the event silent (`set id = 7` ran it). Fix: in
`statement.Touch`, say `ROWID` as the table's `id`.

## 25 (low): a text changed from one invalid UTF-8 to another starts no `after update`

`change.Has` compares the decoded strings, and every bad byte decodes to U+FFFD. `x'ff'` to `x'fe'` as text: saved, no
event. Fix only if cheap: compare the text's bytes for an update.

## Also

- Semgrep: nothing in the branch's files.
- I did not run the full sweep (the coder's gate), and did not re-check the older open lows.
- The probes were a temporary test file in `PLang.Tests`, deleted; no production source was edited.
