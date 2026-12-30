# db-stage1 — coder summary

**Version:** v8 (run 2 of stage 1, `architect/plan/brief-run-2.md`, after the tester's v7). Production: `42b6bb0f9`,
unchanged since v7. Tests: `93e6935e5`. Gate: `v8/gate-tests.md`, no new red.

## What the tester found, and what changed

The tests, not the code. Every break below is the tester's, but the one for the refused `-wal`, which is mine, put in
again: each turned its test red, and was reverted.

| | Finding | Now |
|---|---|---|
| 1 | the weight test measured 0 B | what the test's own thread makes for a row, which no other test changes: 522 B (select) and 559 B (csv), against 1,090 and 1,127 with places of its own for each row. The bound is 820, with a floor of 200 |
| 2 | "never made by a read" couldn't fail | the folder is there, so SQLite could make the file |
| 3 | nothing told the progress handler from `interrupt` | `AStatementThatIsStopped_LeavesTheHalfReadOneBesideItWhole` |
| 4 | a `rollback` | `ARollback_TheRowsAreAsTheyWere` (1 row of 1000 when `begin` and `rollback` count as reading) |
| 5 | the writer's turn | `AWriter_WaitsForItsTurn`, and who only reads doesn't |
| 6 | csv: a short record, a lone `\r` | `TheRowsOfACsv_AreItsRecords`, in `TableTypeTests` |
| 7 | a broken stop hung the run | the statements end by themselves after some seconds, so it is a red test |
| 8 | a folder that is there | `AFolderThatIsThere_IsLeftAsItIs` |
| 9 | `binary`; long SQL; a pool that is gone; a refused `-wal` | a test each; the last in `SqlGateTests`, for `-shm` and `-journal` too |

```csharp
// before: the whole process's memory, where what goes meanwhile cancels out what comes
least = Math.Min(least, GC.GetTotalMemory(true) - before);
// after: what this thread makes. A row weighs no more than that, and the number is the same every run
var row = (GC.GetAllocatedBytesForCurrentThread() - before) / Rows;
await Assert.That(row).IsBetween(200, 820);
```

The tester's way (keep all the tables) was built first and went red once in the full suite, 127 B for 911: another test's
memory went while it measured. What a row weighs held, 494 and 557 B, is the tester's own measurement too.

## What the codeanalyzer found, and what changed (v7)

| | Finding | Now |
|---|---|---|
| 1 | text from a UTF-16 database came back garbled, with no error | SQLite is asked for it as text, so it is UTF-8. Tested over a file in each of the three encodings |
| 2 | a kept statement held the last row it gave | let go as soon as the row is made, or something stops it. Tested with a weak reference |
| 3 | rows kept twice after a change | the array goes once the list a change takes is made |
| 4 | a long text took three times its length | laid out at its length: 1 MB, was 3 |
| 5 | this summary said a waiting writer gives up after 5 s | corrected below |
| 6 | `--debug` reads a whole table | in the backlog: it needs a new member on the locked `list`, and no step reaches it before run 3 |
| 7 | names | `_authorizer`, `_progress`, `fault.Message`, `medium.file.Open`, `column.Create` |
| 8 | `list`'s old summary | says what its rows are |

```csharp
// before: the bytes as the file keeps them, read as UTF-8
raw.SQLITE_TEXT => Encoding.UTF8.GetString(raw.sqlite3_column_blob(statement, at)),
// after: column.Text asks sqlite3_column_text first, and SQLite makes them UTF-8
raw.SQLITE_TEXT => Encoding.UTF8.GetString(Text(statement, at)),
```

The new tests were red before the fixes. Not taken: `Reverse` asking `held.Count` (in 3). It counts elements, and
`Items.Count` rows; in a list with a chunk they differ.

## What this is

C# hands SQLite a statement, its values and its list, and gets a `table` whose rows are read when they're asked for. There
is no action yet: `Setup`, the data sources and the actions are run 3.

```csharp
using var database = new sqlite.@this(place, context);          // or (context): in memory
using var connection = await database.connection.Take();        // one holder's, dead once disposed
var orders = await connection.Run("select id, total from orders where user = @user", value, new allow.select(), context);
```

## What was done

Under `PLang/app/module/db/code/sqlite/`:

1. **One holder** (`connection/`): `Take` makes a new `connection` each time over what SQLite opened (`connection/handle/`),
   which knows its holder and does nothing for anyone else.
2. **A file** (`medium/`): opened at the place the gate answered, in WAL, with all run 1 shuts out. The gate is asked about
   the three files beside it too, and all four are looked at right before SQLite opens them by name. Only `Make()` makes a
   database; a folder it makes is its owner's alone.
3. **Values** (`statement/`, `statement/column/`): bound, never SQL text. A secret goes as `View.Send` judges it. The declared
   type says what comes back.
4. **Kept statements** (`statement/list/`): by SQL and list, 100 a connection. A list is a record, so equal lists are equal.
5. **Rows when asked for** (`list/this.Open.cs`, `statement/answer/`): a kind of `Held`; every read in `list` goes through
   `Held`, and nothing on `list` is overridden.
6. **Shared names and positions** (`table/row/`): for a select and for a csv, which is parsed straight into its rows.
7. **Stopping, and one writer at a time:** a waiter holds no thread and stops with its run. The wait for the turn has no
   limit of its own; whoever has the turn and meets a database somebody else keeps busy gives up after 5 s
   (`DatabaseBusy`).

## The numbers

One machine (planghost, i5-11300H). plang / SQLite alone. "Before" is run 1's code, measured again with the bench's
longer warm-up; it stepped over rows and gave none, so its three select rows did less work than they do now.

| | before | after | SQLite alone (after's run) |
|---|---|---|---|
| an insert | 4.4 µs, 1.0 KB | 3.6 µs, 1.0 KB | 2.1 µs, 64 B |
| one row by its id | 4.7 µs, 1.3 KB (no row given) | 4.5 µs, 1.7 KB (4.0 before the review) | 1.1 µs, 264 B |
| 10,000 inserts | 44.4 ms, 10.0 MB | 35.1 ms, 9.8 MB | 20.4 ms, 0.6 MB |
| first of 100,000 rows | 9.9 ms (stepped over all) | 25.5 µs, 5.8 KB | 1.0 µs, 256 B |
| all 100,000 rows of five columns | 9.9 ms (no row given) | 167.3 ms, 50.1 MB (155.6 before the review) | 91.2 ms, 27.2 MB |
| what those rows weigh | – | 48.1 MB | 26.2 MB |
| csv of 20,000 rows | 21.6 ms, 9.7 MB | 22.9 ms, 7.9 MB (16.3 to 22.9 over four runs) | |
| `where` on 20,000 rows | 27.6 ms, 24.5 MB | 16.3 ms, 14.1 MB | |

- **What plang adds:** 1.5 µs to an insert, 3.4 µs to a select of one row, 0.8 µs and 240 bytes to a row of five columns.
- **The review's fix costs about 0.1 µs a row** with two columns kept as text: one more call to SQLite for each text. It is
  one run of each, so the size is rough. A UTF-8 database doesn't need the call; leaving it out there means each
  connection asks its encoding first. Not done: it is a second way to read a text.
- **Where most of it goes:** a row is a `dict`, and a dict keeps its entries in an `ImmutableList`, one 56-byte node a cell.
  That is private to the locked `dict`, so I left it; it is the next big saving if somebody wants one.
- A row of ours weighs 494 B, and 888 B with names of its own (csv: 557 and 911). The pin is on what is made for one (820, above).

**A root app's birth:** 22 KB more (2137 → 2159, three runs of each in turn), inside the ±25 band, the same time. The rows in
`record.md` differ by 36 KB (2138, 2174), which is outside it. The parts that grew most are .NET's reflection data, and every
root app goes through all the assembly's classes, of which this run adds some. That is older than the branch; it is in the
backlog.

**Not made faster:**
- `first` is 25 µs, not 4: its statement is still being read, so the next run of the same SQL prepares another. Ending the
  first answer early would mean reading it all.
- Values go through `View.Send.Judge` unless they are plain C# values. That is the secret's guard.

## Settled here, smaller than a question

- **Two columns of one name are refused** (`ColumnTwice`): `select a.id, b.id` needs an `as`. A row has one value a name.
- A `decimal` is saved as SQLite's 8-byte fraction, so past 15 digits it isn't exact. A whole number over 64 bits is refused.
- A `datetime` is saved in UTC, without the offset it had.
- Stopping uses SQLite's progress handler, not `interrupt`, which I tried: it also ends another half-read select.
- When a connection goes back, the rows somebody still has are read first. A select without an end that nobody stops is
  then read for ever. A table nobody has any more isn't read.
- SQLite's own words about a failure go to debug, since they may hold a row's values. For an error on a later row they are
  said nowhere.
- A debug diff asks a list its count (`call/Diff.cs`), so with `--debug` a table's rest is read (backlog).
- A read is stopped by the run that made the select. One stopped half-way can't go on: the table ends there, `Cancelled`.
- In a csv with one header twice, a record too short for the second keeps the first's value.

## Tests

111 more, all green: `SqlConnectionTests`, `SqlGateTests` (1, 2, 8, 9), `SqlStatementTests` (4, 5, row 19e), `SqlRowsTests` (6, 7, row 19f),
and the tester's two gaps in `SqlAllowListTests`. Mutated and reverted: a kept statement's values not cleared, the four
files not looked at, a connection back without its rows read. The last two weren't fully caught at first, so I tightened
their tests until they were. The stubs that need an action are untouched.

**Smells checked** on the diff: naked collection, middleman, stored twice, flat copy, opened box, late stamp, fork, second
answer, verb+noun. New names: `medium`, `handle`, `fault`, `statement`, `answer`, `column`, `row`, and `Open` in `list`.

## What's left

- For run 3, from security: a half-read select shows the next select on its connection the old data; rows that are read
  when a connection goes back have no limit; when a list first allows a transaction, a connection that goes back has to
  roll back.

- Run 3: `Setup`, the data sources, the actions, and the stubs with them.
- The plan has whoever waits for a connection from the pool give up after a time. The pool has no limit yet, so nobody
  waits; the number isn't in the plan.
- `synchronous` isn't in the plan either. It is SQLite's default (FULL: safest, slower writes to a file).
- How many rows a change touched and the id it made aren't answered yet; an action will need them.
