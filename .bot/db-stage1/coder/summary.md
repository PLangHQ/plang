# db-stage1 — coder summary

**Version:** v5 (run 1 of stage 1, `architect/plan/brief-run-1.md`, after the codeanalyzer's v4)

## Round 5: every refusal of a list

The codeanalyzer broke three refusals with no red test: `create` making a trigger, `create` selecting (create-as-select),
and the `sqlite_temp` half of `act.IsMain`, which only a read of no column reaches. **No production line changed.**

- Its three rows are in `WhatAnActionIsNotFor_ItsListRefuses` (25 now).
- Gaps in the lists came back twice, statement by statement, so `AList_AllowsWhatItNames_AndNothingElse` asks each list
  about every code SQLite has (0 to 33) and those up to 63 it hasn't: what it allows is written out, and anything else a
  list lets through is red. Main, temp and none said; a program's table and SQLite's own.

```csharp
[Arguments("select", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
```

- Seen red with the three broken at once: the three rows, and the six of the new test they touch. Reverted.
- `untouched` is `stream` (`TableTypeTests`).
- When a list gets a new right in runs 2 and 3, its rows in that test change with it, on purpose.
- That `select count(*)` counts a temporary table's rows still holds (security's finding 2): SQLite says no database for
  the program's own table there either. For the events.

## Round 4: the tests the tester found missing

Codeanalyzer and security passed; the tester failed the tests, not the code: parts of run 1 could be broken with no red
test. **No production line changed.** What is guarded now:

| The tester's finding | The test |
|---|---|
| 1. the connection's settings | `TheConnectionsSettings_AreTheOnesSqliteHas`: all seven, asked of SQLite itself |
| 2. the allow lists | `WhatAnActionIsFor_ItsListLetsItDo` (13 statements), `WhatAnActionIsNotFor_ItsListRefuses` (22) |
| 3. a list joining a table | `AListOfRows_Joins`, `AListWithARowThatIsntOne_IsRefused_AndNoneJoins`, at the end and at a position |
| 4. `!column` alone, `!random` | rows in `ADotIsAColumn_AndBangIsTheTablesOwn`, `ColumnAlone_IsWrittenAsTheFirstColumn`, `Random_IsARow` |
| 5. a column of a table with no rows | `AColumnOfATableWithNoRows_IsNotFound` |
| 6. `!count` on a file that can't be read | `TheCountOfACsvFileThatIsGone_IsTheReadsError` |
| 7. `baseline-failures.txt` | written, beside this file |

```csharp
// before: green whatever our setting is, since no extension 'x' is there
await (await connection.Run("select load_extension('x')", all)).IsFailure();
// after: -1 asks SQLite what the setting is
int Setting(int code) => raw.sqlite3_db_config(handle, code, -1, out int now) == raw.SQLITE_OK ? now : -1;
```

- All the tester's breaks were put in again, in two rounds and with some more (`select`, `query` and `create` each allowing
  whatever they don't name, `defensive`, the SQL limit, `!column`'s value). Each of the six findings went red; all reverted.
- Not seen red: foreign keys and the attach limit, the statements `select` and `create` do let through, and
  `AListOfRows_Joins`. They say what works, and only `query`'s list was narrowed.
- In JSON a column is `{"name":"name","type":{"name":"text"}}`: a type writes its identity there, as every type does.
- What a statement under `query` reads isn't checked, only that it runs: `Run` answers no rows before run 2.

## Round 3: `or` answers through `list.Of`

`list.Of` is `internal` (decision 98), still virtual, and `table` overrides it as before. No other member of `list` opened,
and `surface_golden.txt` didn't move. `or` answers the rows any condition kept through it, in the rows' order:

```csharp
// before: a clone, an empty list added to see what happens, RemoveAt for each row that goes, an arm for a structure
// after
foreach (Data? element in elements)
    if (matches.Contains(element!)) kept.Add(element);
var answer = rows.Of(kept.ToImmutable(), context);
return await answer.Type.Create(answer, context);
```

A comparison, `and` and `or` on a `list<dict>` with one row kept all answer `list`
(`OneRowOfAListOfDict_IsAPlainList_WhateverTheConditionIs`; only `or` was red before the fix). The tests of a nested `or`,
of a table and of a program's structure are green as they were.

**What `where` on 20,000 rows allocates** (MB, the whole step, fourth run; a throwaway probe, not committed; planghost):

| | rows kept | list, before | list, after | table, before | table, after |
|---|---|---|---|---|---|
| a comparison | 2,200 | 55.8 | 55.8 | 57.3 | 57.3 |
| `or` of that one | 2,200 | 70.4 | 57.2 | 72.1 | 58.6 |
| `or` of two | 400 | 107.9 | 93.9 | 109.3 | 95.3 |
| `or` that keeps all | 20,000 | 59.6 | 60.2 | 61.0 | 61.6 |

- "Before" is round 2. Codeanalyzer's 73 and 52 MB were round 1, with other rows, so compare inside this table.
- `or` of one condition is now 1.4 MB over the comparison: the elements held once, and the set of those kept.
- `or` of two costs about two comparisons, since each condition judges every row, also one already kept.
- Where `or` keeps every row it costs 0.6 MB more than before: the answer is always a new list, where nothing was
  removed before.

## From round 2, still so

- An `or` in an `or` answers its rows; a secret in a table's row is named `t[1].password`; a write to a column stays refused
  in the table's words (decision 99).
- A connection disposed twice is held by two: run 2's.

## What this is

The two things the db module stands on: SQLite opened so that a statement can do only what its action says, and `table`,
the type a select will answer and a csv already is.

## What was done

**1. SQLite, opened with its list** (`PLang/app/module/db/code/sqlite/`). SQLite's authorizer works from C# as the plan says.

- `this.cs`: the database (in memory), which owns its connections. `connection/list/this.cs`: the pool, `Take()`; a
  connection goes back when it is disposed.
- `connection/this.cs`: opens, shuts out what the plan lists (no extensions, `defensive`, `trusted_schema` off, no
  attached databases, foreign keys on, a value at most 100 MB, SQL at most 1 MB) and refuses to open if SQLite doesn't take
  one of them. `Run(sql, allow)` prepares, runs and lets go one statement.
- `allow/`: a short list for each action, a class each: `select`, `query`, `create`, and `nothing` (the pool's).
  `allow/act/`: one thing SQLite asks about, and its words.
- **The list is in force while the statement runs too, not only when it is prepared.** SQLite asks about `vacuum into`,
  about pragmas read as tables (`select … from pragma_database_list`), and again after the tables have changed, only then.
  The plan says "asked when a statement is prepared", which isn't the whole of it. Run 2, where a statement stays open
  between reads, has to set the statement's own list before every read, not only before the prepare.
- The callback is registered once and held by the connection; it looks at the list in force. Registering it again for each
  statement would make SQLite prepare every open statement again.
- A database's error is plang's own, by its code; SQLite's words go to debug.

**2. `table` is a list** (`PLang/app/type/table/`, decisions 75 and 76).

- A dot is a column, `!` is the table's own. `table/column/this.cs` is `!column`: the first alone, `.list` all, each
  `{name, type}`. The columns are held as `property.list`, which a schema's fields are too.
- `sort`, `where`, `distinct`, `flatten`, `reverse` and each group's items answer a table with its columns. In `list` one
  member was added for it (`Of`, internal, decision 98).
- `.Rows` and `.Headers` are gone with all that used them. What a table writes in plang's own format is unchanged.
- `surface_golden.txt` re-pinned for 75 and 76: only `table`, and `column` under it. No other line moved.

```plang
- read orders.csv, write to %order%
- write out "%order!count% orders, the third is %order[2].product%, the first %order.product%"
```

## Small decisions of mine

- **SQLite is only in memory in this run.** Opening a file, through the gate, belongs to the data source (run 2).
- **`create` refuses `create table … as select` and triggers.** The first asks to select, the second is refused under
  `query` and `execute`. Run 2 may want either in `Setup`.
- **SQL that is wrong says only that it is wrong,** in plang's words: the plan sends all of SQLite's to debug. While a
  statement is prepared those words name a table or a column, never a row's value, and the build's check (run 3) will
  want them for the llm.
- Security also asked for limits on the number of variables and on a `like` pattern. The brief names two, so those two
  stand at SQLite's own (32,766 and 50,000).
- **A row added to a table** has to be a dict with none but the table's columns; else the step stops (`RowRefused`).
- **`!count` on a csv file nobody has opened opens it** (`type/item/content/this.cs`), only for a fact the type its name
  says has. A `.plang` file's name doesn't say what it holds, so `!count` is there once it's opened, as `!key` is.
- **`if %t% is list` is false for a table;** `is table` is true (settled, decision 99).
- A column's type is `text` from a csv. Read back from plang's own format it is `item`, since that format writes only the
  names and mustn't change.
- A column named by a number: `%t.2024%` is the column, `%t[1]%` a row.
- A class that has `[Kinds]` itself is a type of its own, whatever it's built on. Without it a table was `{list, table}`.
- In JSON Lines a table is now a record for each row, as a list is.

## For run 2: a row that isn't read yet

`Items(context)` and `At(index, context)` are virtual, so a select's table can read as far as it's asked, and `IsEmpty` and
`IsTruthy` can be overridden to ask for the first row only. The rest reads the rows held (`_held`) directly: `CountRaw`,
`Count`, `Stored`, `Slots`, `Copy`, `Clone`, `Reverse`, `Joined` and every change. They would all answer from the rows read
so far, and be wrong.

So one thing has to open inside `list`: those go through one `private protected virtual` that answers the rows held, which a
select's table overrides to read the rest first. No new member for others. Two things follow from its being sync:

- An error while the rest is read can only be thrown (an `AppException` carrying it), not answered.
- SQLite reads its rows sync, so it costs nothing there. A database over a network would hold a thread meanwhile.

## Tests

- `SqlAllowListTests`: the three named, and four of mine (asked only while running; a second statement; the list after a
  collection; what the connection shuts out under any list). The pool's was seen red with the list left on.
- `TableTypeTests` whole; `TableStepTests` (new): list steps on a table.
- `ReadIntoIsATable.test.goal` read `%r.count%` as the row count, which decision 75 replaces. It says `%r!count%` now, and
  its `.pr` is the builder's.
- `ACsvToo.test.goal` is built by the builder and passes.

**The gate** (`./dev.sh full` on f48bd6aa9, `v5/gate-tests.md`): C# 12,175 tests, 146 red, all in Modules, none new by name:
145 are the stubs of runs 2 and 3, one was red before this work
(`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`). plang: 542 pass, 0 fail, 1 skipped, 25 stale (all in
`test/plan/db/`, not built yet). Commits after f48bd6aa9 touch only `.bot/`.

New in v2: an `or` in an `or`, and one under an `and` in an `or`, on a plain list and on a table; an `or` over a program's
structure; a write to a column; a secret in a table's row. The nested ones and the structure's were seen red with the old
copy put back; the column's before its fix.

## Smells checked

Patterns: a birth fact (a table's columns), one door (`Take`), the value answers (`allow`, `act`), a type per kind. Checked:
naked collection, middleman, flat copy, stray helper, late stamp, clr leak, fork, second answer, verb+noun, glued name.
New names: `sqlite`, `connection`, `connection.list`, `allow`, `act`, `nothing`, `Take`, `Run`, `table.Column`,
`table.column`, `list.Of`.

## What's left

- Codeanalyzer and the tester look at the tests of rounds 4 and 5; then runs 2 and 3. Security's three findings (`../security/v3/result.md`) are run 2's
  and the events'.
- Nothing teaches the llm `!count` or `!column.list` for a table yet; the builder's to see when it builds that test.
