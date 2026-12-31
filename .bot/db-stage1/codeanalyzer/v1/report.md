# codeanalyzer v1 — db-stage1 run 1

**Verdict: NEEDS WORK (fail), fix: coder.** Judged `440ef7a83`.

Patterns at stake: one door (a list's own way to answer "some of my rows"), the value answers, a type per kind.

## 1. MAJOR: `or` inside `or` answers no rows, on every list (regression)

`PLang/app/module/list/type/query/where/condition/or/this.cs:38-42`, with line 22.

Probed on `[{a:"1"},{a:"3"},{a:"5"}]`:

| query | answer |
|---|---|
| `{where: {or: [a==1, a==3]}}` | 2 rows |
| `{where: {or: [{or: [a==1, a==3]}]}}` | **0 rows**, success |

On a table it is the same: nested `or` gives `[]`, and `or: [{and: [{or: [a==1]}, a==1]}, a==3]` gives one row of two.
No error, so a program goes on with wrong data. No test nests an `or`, so the gate is green.

Why, on a plain list (read from the code): `rows.Copy()` makes new `Data` for every row. The outer `or` knows a kept row
by reference (`ReferenceEqualityComparer`), so what an inner `or` answers is never found again. On a table there is a
second trap: line 22 builds a plain C# `list` carrying the type `table`, and line 42 then asks `table.Create` to accept it
(`value is @this table` is false).

The same lines also cost a deep copy of the whole list: on 20,000 rows `where` allocated 52 MB, `where or` 73 MB.

### Root-cause smell
- **Symptom:** `or` has to give a table its columns back (`or/this.cs:36-42`).
- **Producer:** `list.Of` (`type/item/list/this.cs:187`) is the one door for "these rows, my kind", and it is
  `private protected`, so a query condition can't ask it.
- **Why this is symptom-patching:** tells 5 and 9. It copies the list and removes rows to imitate the door, and branches
  on whether the copy is the same object (also the **fork** smell).
- **Root-level fix:** `or` answers its kept rows through `Of`, as `Where` does.

**The fix, and what needs a yes.** Making `Of` reachable from the query (`internal`) is a new member on `list`, which is
locked, so the brief says ask the architect. That is the one I'd take.
Without a new member (**not tried**): drop rows with `RemoveAt` on `rows` itself, which shares them and keeps the
references, instead of on a copy. A program's structure must still take the plain-list arm, since `RemoveAt` changes it
where it stands. Line 22 should in either case build the inner list as `list`, not as `rows.Type`.
Either way the test is a nested `or`, on a plain list and on a table, seen red first.

## 2. `table` overrides `Write` to do what `list` already does, and names the wrong place

`PLang/app/type/table/this.cs:121-128`. **Deletion test (mutation, reverted):** with the override removed,
TableTypeTests 27, TableStepTests 14, KeptFileTests 141 and TypedReaderRoundTripTests 19 all pass. With it, a secret in
a row added to a table is refused as `t.a`; without it, `t[0].a`, as a list says it (`l[0].a`). The secret is stopped
both ways and shows as `****` both ways, so nothing leaks. Delete it; the golden loses that one line under `table`.

## 3. Minor: a write to a column answers in a list's words

`set %t.a% = "x"` on a table: `CannotSetChild: cannot set '[a]' on a list of 2 — index out of range or not a whole
number`. A dot reads a column of the first row, and the refusal of the write talks about an index. A plain list refuses
`%list.field%` writes too, so keep the refusal and let the table say it in its own words (name the column, and
`%t[1].a%`). Whether the write should go to the first row instead is the architect's to say.

## Smaller

- `db/code/sqlite/connection/this.cs:50-53`: when SQLite doesn't take one of the settings, `code` is OK and the error
  reads "The database stopped, with its code 0". Say which was not taken.
- `db/code/sqlite/connection/list/this.cs:42`: `_free.Contains` only guards a second `Dispose` while the connection is
  still free. Dispose, someone takes it, dispose again, and two hold one connection. Matters from run 2, where it is shared.
- `type/table/column/this.cs:28,34,42,47`: `_table.Column.FirstOrDefault()` four times; one private `First`.
- `type/table/this.cs:96,118`: `bang` and `Named` are **creative names** (they are the hint and the columns' sentence).
- `type/item/list/this.cs:12-18`: the class doc describes a `[JsonConverter]` the class doesn't have (older, 48945574ff).
- `test/plan/db/app/type/table/ACsvToo.test.goal` leaves `orders.csv` untracked after a run (the builder noted it):
  ignore it.
- Older glued names in touched files: `AddRaw` (a8ffdf8782), `CountRaw` (05e775f824), `ContentText` (c4fb838457).
  `CountRaw` reaches far past this branch; backlog rather than rename here.

## Pass 1b, smell by smell

| smell | |
|---|---|
| glued name | older only (above) |
| creative name | yes: `bang`, `Named` |
| naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off | no |
| stray helper | no worth acting on (`column.One`, `connection.IsEmpty` are private and local) |
| broken seal, opened box, clr leak, late stamp, envelope | no (`sql.RawText` is SQLite's own boundary) |
| fork | yes: finding 1 |
| eager placement, verb+noun | no |
| second answer | noted, not a finding: `list.Of` and `list.Holding` both answer "my kind over these rows"; they differ for a plain list (element kind) |

Nothing here is on `obp-cleanup.md`. `Tools/ObpScan --tree` flags no member under `type/table` or `module/db`.

## Per file

- **`module/db/code/sqlite/**`:** reads well, a class per list, the list in force during prepare and step. NEEDS WORK only
  for the two smaller points. Getting past the list is security's.
- **`type/table/**`:** finding 2, 3. No list step asks whether it was handed a table; all answer through `Of`/`Holding`,
  except `or` (finding 1).
- **`type/item/list/this.cs`:** the `Of`/`Answer` change is clean.
- **`type/item/content/this.cs`:** clean. Probed on unopened csv files, with rows and without: `!count`, `!first`,
  `!last`, `!random`, `!all`, `!column`, `!column.list` all answer.
- **`type/item/this.cs`:** only the changed lines and navigation read, not the whole file. The `[Kinds]` line is clean.
- **`where/condition/or/this.cs`:** MAJOR.

## Locked core

No member others can call was added to `list` or `item`. Added: `list.Of` (`private protected virtual`) and
`list.Answer` (private), which the plan allows ("what a list has to open up is inside it"). New plang type `column` (in
the golden, under decisions 75/76). Changed behaviour: `content.Fact` opens content for a fact of its type; `[Kinds]` on
a subclass makes it a type of its own.

## The builder's part

Fine. `ACsvToo` built (14 steps) and passes here on a rebuilt binary; the other three table tests are stale as planned.
Its note that teaching at the type's description never reaches the writer is for the architect. Nothing for the builder
to redo.

## Bench (planghost, i5-11300H)

`440ef7a83`: sub birth 0.07 ms / 39 KB, root 9.45 ms / 2138 KB, sub request 0.69 ms / 209 KB, root request
15.09 ms / 3590 KB, held flat at 2.1 MB, ptest 4.3 s (529 pass), sweep 76.1 s (Modules red: the stubs of runs 2 and 3),
build 16.5 s clean / 6.7 s incremental. Against the last planghost row on the parent's line (kept-values `a69551c9b`:
39, 2176, 206, 3588): within band. Sub request is +3 KB over the lowest on record (206), at the band's edge; this run has
no A/B for it, so I can't say whether it came from the equal-and-empty merge or from here (equal-and-empty read 211
against a base of 208 on the other machine). Not blocking.

## Not done

The full C# sweep's reds were not compared by name (the bench only says which suite is red); that is the coder's gate
and the tester's.
