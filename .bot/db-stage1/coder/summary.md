# db-stage1 — coder summary

**Version:** v2 (run 1 of stage 1, `architect/plan/brief-run-1.md`, after codeanalyzer's review of v1)

## What the review found, and what was done

1. **An `or` inside an `or` answered no rows,** on every list, with no error. An `or` knows a kept row by reference, and
   the inner one answered copies. Now the rows none kept are taken out of the list itself, so the elements stay the same.

   ```csharp
   // before: a deep copy, whose elements the outer `or` doesn't know
   if (rows.Copy() is not List kept || ReferenceEquals(kept, rows)) …
   // after: a value answers a change with a new list of its kind, elements shared; a program's structure answers itself
   var same = (List)rows.Retype(rows.Type);
   var kept = same.Add(new List(plain));
   if (ReferenceEquals(kept, same)) … a plain list
   ```
2. **`table` no longer overrides `Write(IWriter)`:** a secret in a row is named `t[1].password`, as a list says it.
3. **A write to a column is refused in the table's words:** "the column 'name' is set in one row, named by its position:
   [0].name is the first row's." Still refused, with the same key. It's an override of `item.Set` on `table`.
4. A setting SQLite doesn't take is named in the error (not tested: no way to make SQLite refuse one). `bang` and `Named`
   are `hint` and `Sentence`, the first column is looked up in one place, the stale comment on `list` is gone, and
   `orders.csv` is ignored.

**Not done:** a connection disposed twice, after somebody else has taken it, is held by two. The fix is something handed
out for each `Take`, and belongs to run 2, where the pool is first shared. `AddRaw`, `CountRaw` and `ContentText` keep
their names: they're on `list` and `content`, and the review puts the widest of them in the backlog.

**For the architect, to allow or not:** let the query reach `list.Of` (`private protected` to `internal`). The four lines
above then become one, as `Where` does it. It's a member others can call on a locked type, so I haven't built it. Also
open from the review: should `set %t.a% = …` write in the first row, as the read does?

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
  `private protected virtual` was added for it (`Of`); nothing others can call.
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
- **`if %t% is list` is false for a table;** `is table` is true. The plan doesn't say. A yes would change `type.Is` for
  every type.
- A column's type is `text` from a csv. Read back from plang's own format it is `item`, since that format writes only the
  names and mustn't change.
- A column named by a number: `%t.2024%` is the column, `%t[1]%` a row.
- A class that has `[Kinds]` itself is a type of its own, whatever it's built on. Without it a table was `{list, table}`.
- `where … or …` keeps the table by taking out of it the rows none kept (see the review's first point).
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

**The gate** (`./dev.sh full` on df7c80b69, `v2/gate-tests.md`): C# 12,109 tests, 146 red, all in Modules and the same names as in
v1: 145 are the stubs of runs 2 and 3, one was red before this work
(`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`). plang: 542 pass, 0 fail, 1 skipped, 25 stale (all in
`test/plan/db/`, not built yet). Commits after df7c80b69 touch only `.bot/`.

New in v2: an `or` in an `or`, and one under an `and` in an `or`, on a plain list and on a table; an `or` over a program's
structure; a write to a column; a secret in a table's row. The nested ones and the structure's were seen red with the old
copy put back; the column's before its fix.

## Smells checked

Patterns: a birth fact (a table's columns), one door (`Take`), the value answers (`allow`, `act`), a type per kind. Checked:
naked collection, middleman, flat copy, stray helper, late stamp, clr leak, fork, second answer, verb+noun, glued name.
New names: `sqlite`, `connection`, `connection.list`, `allow`, `act`, `nothing`, `Take`, `Run`, `table.Column`,
`table.column`, `list.Of`.

## What's left

- Codeanalyzer looks again; then runs 2 and 3.
- The architect: `list.Of`, and whether a write to a column reaches the first row (both at the top).
- Nothing teaches the llm `!count` or `!column.list` for a table yet; the builder's to see when it builds that test.
