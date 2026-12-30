# db-stage1, run 5: re-review (v17)

**Verdict: CLEAN. PASS, tester next.** Code judged: `461bb9aae` (coder `74d605da5`; the later commits change `.bot/`
only). Diff from `cee4f4780`.

## v16's finding: closed

plang's own id is a `long` again (`connection/this.cs:89`), bound with `sqlite3_bind_int64` (`statement/this.cs:141`).
An id a row or the step brings stays a `data` and is judged, on the same path as before.

`BENCH_DB` whole db part, planghost, 11th Gen i5-11300H, load 2.88. Row in `Tools/Bench/record.md`.

| | v15 code (`4321eff3f`) | v16 code (`cee4f4780`) | now |
|---|---|---|---|
| Insert, a step | 40.7 KB | 41.4 KB | 40.8 KB |
| Insert, no `Value` | 5.9 KB | 6.5 KB | 5.9 KB |
| List of 10,000 | 74.9 ms, 42.1 MB | 89.9 ms, 52.0 MB | 75.0 ms, 42.1 MB |
| the same, two foreign keys | 104.9 ms, 61.9 MB | 120.9 ms, 71.8 MB | 107.2 ms, 61.9 MB |
| Loop, 10,000 | 418.8 MB | 425.3 MB | 420.2 MB |

Selects, request apps, held memory, starts and table show nothing that the diff explains or that is new against the
branch's earlier rows.

## The five passes on the diff

**OBP, by pattern:** *the value answers, asked only of what needs asking*: kept. A number plang made is not judged, what
comes from outside is. No finding. **1b:** glued name, creative name, naked collection, middleman, cross-file lock,
stored twice, split lifecycle, flat copy, raw hand-off, stray helper, broken seal, opened box, clr leak, late stamp,
envelope, fork, eager placement, second answer, verb+noun: each no. `Bind`'s two parameters (`id`, `snowflake`) are one
or the other, the shape v16 offered. No locked surface changed. ObpScan was not rerun (no member added).

**Simplification, readability:** clean. Return early: clean.

**Behaviour:** an `update` or `delete` gets neither id (`IsNew` false), so an `@id` there still comes from `Value` or
the row. A row that lacks its own id field gets `Id()` null and so plang's. `write.Row` answers the same value as before
v16.

**Deletion test (mutation, reverted):** with plang's id bound as NULL, so that SQLite numbers the row while the step
answers plang's number, 10 tests go red: 4 in `ListAndFormTests`, 5 in `DatabaseRunTests`, 1 in `RowWriteTests`.

## Builder

v11 says nothing to build. Right: no teaching, goal or `.pr` changed.

## Not rerun

The full sweep and `plang --test`: the coder's gate on `74d605da5` stands (the branch rule, one full run per commit).

## Still with the architect (from v15, not the coder's, not blocking)

An unused `Value` key is ignored; no list sees `or replace`; 137 counts reads, not which list; "has fields" on `item`
(locked).
