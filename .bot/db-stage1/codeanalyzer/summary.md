# db-stage1: codeanalyzer summary

**Version:** v43 (coder v47). **Status: FAIL → coder.** Code `3e178c14cc`. Report: `v43/report.md`.

## What this is

Events on the tables and columns of a program's database: a goal runs before or after an insert, update, delete or
select, handed the rows. The third run closes two ways round a `before update` event (security v19: `insert or replace`,
and `set rowid =`).

## What was done

The guard holds; probes found no way round it. Two small fixes for the coder, both in module `db`:

1. `hook/this.cs:168`: `IsReplaced` is worked out for every deleted row, though only an update guard reads it. 56 bytes a
   row, 14% of a 20,000-row delete with an `after delete` event.
2. `statement/this.cs` `Table`: a naked dictionary filled from `connection/this.cs:63-66` (from `c9a4a33c1`, missed
   before).

Db bench: bytes unchanged with nobody listening. After the fix the next in line is me, then security (the brief's chain).

## Code example

```csharp
// now: answered before it is asked
case raw.SQLITE_DELETE when table.Guard(IsReplaced(table, database)) is { } moment:
// the table asks only when it guards an update
_isDeleteGuarded ? "delete" : _isUpdateGuarded && /* replaced */ ... ? "update" : null
```

## For v2+ after review

v42 passed; security v19 then failed on `insert or replace`. The coder's v47 stops a row that is put in the place of
another. That part is right.
