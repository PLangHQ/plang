# db-stage1, run 5: re-review (v16)

**Verdict: NEEDS WORK. FAIL, fix: coder.** One thing, and it comes from a fix I asked for. Code judged: `cee4f4780`
(coder `a1e3c65b8`; builder `4321eff3f` to `cee4f4780` changed no source). Diff from `e5c9b41e2`.

## v15's findings: all five closed

1. `Field` name the SQL lacks: `FieldUnread`, before any row, for a form, a list and an empty list. The test covers
   insert, upsert and update (the coder saw it red).
2. `id.@this next` gone (`handle.id`), `Field: var field`. 3. The field's text is kept beside its code.
4. A new row's id is always a `data`. 5. `Empty(context, work)` once, for `Create` and `Alter`.

The builder's part is right: nothing to build.

## To fix

### 1. Every new row's id is now a `Data`, judged by `View.Send`: an insert costs 600 B more, a list row 1 KB more

**Pattern: the value answers, asked only of what needs asking.** `code/sqlite/connection/this.cs`
(`new data.@this("id", _handle.id.Next(), …)`), `statement/this.cs` `Bind` (`await Bind(i + 1, id, context)`).

plang's own id was a `long` bound directly. Now it is a new `Data`, goes through `View.Send.Judge` (a send's view, made
per id) and `Secret`, and is answered as an item. A number plang has just made holds no secret and no variable.

A B A B, one sitting, planghost, v15's module against head's (bytes are exact):

| | v15 | head |
|---|---|---|
| Insert, a step | 83.3 / 83.9 µs, 40.7 KB | 86.1 / 86.7 µs, 41.3 KB |
| Insert, no `Value` | 5.9 KB | 6.5 KB |
| Loop, 10,000 | 923 / 931 ms, 418.7 MB | 947 / 957 ms, 424.7 MB |
| 10,000 rows in one step | 73 to 75 ms, 42.1 MB | 85 to 90 ms, **52.0 MB** |
| the same, two foreign keys | 102 to 105 ms, 61.9 MB | 113 to 121 ms, **71.8 MB** |

(The two list rows are not strict A B A B; their bytes repeat exactly.) Restoring the v15 module gives 42.1 and 61.9 MB
again. A mutation that binds the id raw but keeps the `Data` gives 47.9 MB: about 4 MB is the judging, about 6 MB the
`Data` and the item it answers. All reverted.

The list is what this run is about (brief, "Fast"), and no decision explains the growth.

**Fix:** plang's own id is a `long` again, bound and answered as one; an id a row or the step brings stays a `data` and
is judged (it can be a secret). v15's #4 called `object? id` a fork and asked for one type: that was my mistake to ask
without measuring. Two typed things (`data.@this? own, long next`) or the old `object? id` are both fine by me. Then
`BENCH_DB=list` and `step` read v15's bytes. No new test needed.

## OBP

**1a:** nothing new. **1b:** each smell no on the v16 diff (the v15 creative name, stray helper and fork are gone; C,
"has fields" asked in two questions, stands with the architect). Return early: clean. No locked surface changed.

## Deletion test

Without the `FieldUnread` check, `AFieldTheSqlDoesntName_Stops` fails (the coder's red).

## Still with the architect (from v15, untouched, not the coder's)

An unused `Value` key is ignored; **A** no list sees `or replace`; **B** 137 counts reads, not which list; **C** "has
fields" on `item` (locked).

## Bench

Rows in `Tools/Bench/record.md` (`cee4f4780`, codeanalyzer v16), db parts only, as the diff is module/db. `update` step
53.6 µs, 23.9 KB (was 53.3, 23.8). Select, request apps, held memory, starts and table: as v15.
