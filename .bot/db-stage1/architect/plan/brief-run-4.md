# Run 4 of stage 1: a program with a database of its own

`Setup`, `create`, `insert` and `select` on the main database, on top of what runs 1 to 3 built. For everyone in the chain: coder, builder, codeanalyzer, security and tester. The branch isn't finished after this run, so nothing is merged, and docs and the auditor aren't in it.

**Read first:** `start.md` beside this file, "Stage 1". The decisions are in `../summary.md`; new for this run are 111 to 125. Run 3 is read by the architect and stands (a75c28436).

**Not here:** data sources other than `data` (run 7), what the build checks and shows the writer (run 6), and `update`, `delete`, `upsert`, `query`, `execute`, `alter`, `drop`, a whole list or a form in an `insert` (run 5). Build only what is here.

## The second round (2026-12-30, after the builder's question)

The coder's first round is read by the architect and stands. The nine plang tests aren't built, since the build refuses SQL that the step doesn't hold word for word (`builder/v4/result.md`). The answer to the builder's question is (a).

**Coder,** this and nothing else:

31. `[Implied]` on `Sql` in `select`, `insert` and `create` (127): the step gives the SQL in other words, which is what the attribute is for. Say it in `Documentation/v0.2/build-checks.md` too, beside `on.error`'s `Key`. If a golden moves, pin it again with 127 as its reason.
32. **What the action itself costs.** You measured 26 µs and 4 KB of an insert that isn't told by its parts. Tell it by its parts, and take away what is made again at each step and is the same each time. One I see by reading, and haven't measured: `source.File` puts its path together with three `Combine` at every action. An hour at most; what is left then is told by its parts in your summary. The values' dict (47 µs) is not yours here, it's in the backlog.
33. `ASecondSelect_SeesWhatWasWrittenSinceTheFirst` stays green when the open rows aren't read, so it guards nothing. Make it red without that reading, or take it out if `ACalledGoalsSelect_SeesWhatWasWritten` says the same.

`./dev.sh full` on your last commit, as before.

**Builder:** the nine tests, built and green, as below. `limit 1` with `return 1` stays (128), and its reason in `select.notes.md` becomes the real one: the database then looks for one row only. With an `order by` on 100,000 rows that is 4 ms instead of 29 (Python, SQLite 3.37.2). Teach what the SQL should be, never what the build check looks for.

**Codeanalyzer, security and tester:** your parts below, on all of run 4. What the coder names for reviewers in `coder/summary.md` is for you to judge.

## What the developer sees

```plang
Setup
- create table users, columns: name(text, not null), email(text, unique)
- insert into users, name="Admin", email="admin@example.is"
- save "made by setup" to 'config.txt'

Start
- insert into users, name=%name%, email=%email%, write to %id%
- select * from users where id=%id%, return 1, write to %user%
- select count(*) from users, return 1, write to %count%
- select * from users where id in %ids%, write to %some%
- select * from users where name contains %part%, write to %found%
```

- `Setup` runs before `Start`, each step once in the app's life. A step that is added runs at the next start, wherever in the file it stands.
- Every table has `id`, and the program never says so. An `insert` answers the new row's id.
- `return 1` gives the row, the value itself when it has one column, and empty when there is no row.
- `create` in any other goal stops the step.
- A table that is there already gives a warning, and `Setup` goes on.

## Coder

**The actions**, `module/db/select.cs`, `insert.cs`, `create.cs`:

1. Each has `Sql`, a text with no variable in it, and `Value`, a dict with the value of each `@name`. `select` has `One` too, false by default: the step said `return 1`. With it, only the first row is read, and the connection goes back at once.
2. An action hands itself on to its data source, which hands it to its database (96). There is one data source now, `data`. The database is found by its kind's name in the code registry (`app.Code.Get<T>("sqlite")`), so `sqlite` is shipped there as an `ICode`. No action and no data source asks which database it is.
3. `data`'s file is `.data/.db/data/data.sqlite`. It's made at the first write, and a `select` never makes it (24, 45). In a test it's in memory, one for each test, as plang's own store does it (`store/sqlite/this.cs`, `Test`).

**How safely a save is written** (122, Ingi): `%!db.setting.synchronous%`, a choice of `normal` and `full`, on the module's own setting class, as `archive` has its `level` (`module/archive/setting/this.cs`). **SQLite's implementation reads it itself** and says it to SQLite in its own way; no action and no data source reads it or hands it on. Another database will read what it knows from the same `%!db.setting%`.

- `normal` is the default: SQLite doesn't wait for the disk at each save. The journal is WAL (run 2), so a power cut can lose the last saves and never damages the database, and a crash of the program alone loses nothing. An insert into a file took 10 µs instead of 533 (Python, on the architect's machine).
- `full` waits at every save.
- `- set %!db.setting.synchronous% = full` holds from the next save on, also on a connection that is open already. So a connection knows what it was last told, and SQLite is told again only when the setting differs, before a transaction begins.
- plang's own store isn't changed.

**The id** (22). The provider makes it: the time, ten bits that say which process, and a counter of twelve, as v0.1's `IdHelper` did. A sub app finds its maker's provider in the registry, so a process has one counter. A counter for each app would give two requests the same id.

4. The SQL of an `insert` names the column with `@id`. When `Value` has no `id`, plang's is given. An `insert` with no `@id` is refused, and the error says how it's written.
5. `create table` that leaves a table without `id`, a whole number and its primary key, is undone, and the error says so. SQLite is asked (`table_info`), never the SQL's text.

**Rows that are half read** (112, 113). This replaces "one connection for each data source in a run" (88), and takes code away from `handle`:

6. **Before a db step runs, the answer still open in its run is read to its end,** before a `select` too. So a run has at most one open answer, a statement is never asked for while its rows are being read, and a later step never sees old data (security, v5). `_open` becomes one, and `IsTaken` goes with the loops in `Take`. The table keeps each row that is read anyway, so it costs no more memory than a `foreach` does.
7. A connection is held while a step runs and while its answer is open, and no longer. So a goal that waits for a web page holds none.
8. The open answer lies on its goal's frame (`SetItem`), and a step finds it by looking outward through the frames. A frame disposes what lies on it when it ends (90): the rest is read then, and after a cancel it's closed instead. A frame with nothing on it, which is nearly every one, must cost nothing more.
9. **What nobody asked for is read for five seconds at most,** at a goal's end or before another step. After that the answer ends, and whoever asks for a row past the ones that were read gets an error that says why. Otherwise a view with no end, in a file somebody gave, hangs the program after the step's own time limit is over.
10. **A stop between two rows stops the one who asked,** and the table goes on when it's asked again. Only a stop in the middle of SQLite's own step ends it.
11. The pool has at most 16 connections. When all are out, the open answers among them are read to their end first, and then the step waits as it does for a busy database, five seconds, and stops with an error in plang's words.

**Values:**

12. **A list is one value, its json, everywhere** (117). `in` reads it with SQLite's own function: `where id in (select value from json_each(@ids))`. So an empty list finds nothing, 40,000 ids work, and the SQL is one statement however long the list is. A `select` that is given a list and never reads `json_each` is refused, since `in (@ids)` would find nothing and say nothing; the authorizer says which tables a statement reads. Run in Python (SQLite 3.37.2): the ids are found through the table's own key. The first use of `json_each` on a connection also asks the authorizer for updates of `sqlite_master`, which the list for `select` refuses, so use it once when the connection is opened, before the authorizer is set. A date in a list has to be written as a date in a column is.
13. `contains` is `instr(lower(name), lower(@part)) > 0`, so a `%` in the value is only a `%`. SQLite's `lower` knows only a to z; that goes to Ingi later, so don't solve it here.

**`Setup`:**

14. `Launch` runs it before the app's goal, as the User actor, since it's the developer's own program. A build doesn't run it. It's `/Setup.goal` or `/setup/Setup.goal`; with both there the start stops and says so. The rest of the folder `setup/` is ordinary goals (60), so look at each use of `IsSetup`.
15. **Whether a step has run is asked where it did its work** (58): in the database, or in the system store's table `setup`. A db action that runs under `Setup` saves its mark in the same transaction as its work. When no database has marked the step, the system store does, after it. So nobody asks whether a step is a db step.
16. A step is known by the hash of its text, and by which one it is among those with the same text (44).
17. Two processes that start at once: a db step takes the place to write, looks for the mark again, and only then does its work. The pool's turn to write (`connection/list`, `_turn`) is held for the whole transaction, not for each statement in it. Other steps can run twice, which the docs will say.
18. A sub app on its maker's folder shares the stores, so all has run there already. **A request app must not pay for finding that out:** the bench's part `request` shows it. An app that a test starts has its own stores in memory, so its `Setup` runs.
19. A step that fails stops the start, loudly. What ran before it stays, and the next start goes on from it (59).
20. `create` runs only as `Setup`'s own step: the nearest goal's frame outward is `Setup`'s, and it's running. An event's goal or a called goal can't.
21. **A table, view or index that is there already is a warning** on the running actor's `error` channel, and the step counts as run (16, 91). It holds for `if not exists` too. SQLite asks the authorizer about a table and a view by name before it looks whether it's there, so the provider knows the name without reading the SQL or the error's text; for an index it doesn't ask, so there the provider compares its list of indexes. When the table lacks a column the step names, the warning names the column: make the step's table in an empty database in memory, and compare the two.
22. These go: `IsTolerableError` and `context.Setup`, with the tests that exist for them, and `test/app/setupgoal`.

**What a statement may do:**

23. plang's own statements (begin, save, undo, the mark) run under a list of their own that no action has. The table with the marks is refused to every action by its name, whatever the column, also when SQLite names none (`select count(*)`; security, run 1), and through a view.
24. A connection that goes back with a transaction open undoes it.
25. A `-wal`, `-shm` or `-journal` whose place isn't the database's own with that ending is refused by us, instead of trusting that SQLite does (security, v5).
26. No new "is it a dict, a list, a table?" in C# (105).

**Left from run 3's reviews,** in files this run opens anyway:

27. The list of types says that `row` and `table` have `.count`, a number, which comes from `dict` and `list`. On both, `.count` is a column, and the builder reads that list. Take it out of theirs, with no change in `dict` or `list`.
28. "Find the column, else add it and make the array longer" is written in three places (`column.list.Take`, `row/serializer/Reader.Cells`, `table/serializer/Plang.cs`). One member on `column.list` does it. Its own `Take` stands beside LINQ's `Take`, so one of them gets another name.
29. A csv header or an SQL name `@schema` gives a row a name that `dict` keeps for itself. Refuse it where the columns are made.
30. Two tests: a csv with the headers `a,A,b` and the record `1,2,3` gives `a` = 2 and `b` = 3; and `foreach` over a table, through the step.

**Bench:** the part `db` gets an insert, a select of one row and 10,000 inserts through a step, beside the ones from C#, so what an action adds is seen.

**Teaching:** `os/system/modules/db/` gets a description, notes and examples for the module and its three actions. A column's type is written with plang's word (`text`, `number`, `bool`, `datetime`). The files in `os/system/modules/db/Builder/` are v0.1's; look for who uses them, and if nobody does, name them in your summary and leave them.

**Tests.** The C# tests that turn green now are in `SetupRunTests` (not those about a user's database, a data source, an added column or the build's warning), `DatabaseRunTests` (not the whole list, the `insert … select`, or the `update`), and `SelectReadingTests` (not the two in a transaction, which are stage 3's). Four change with the decisions:

| Test | Now |
|---|---|
| `AListLongerThanTheDatabaseTakes_StopsInPlangsWords` | 40,000 ids are found (117) |
| `MoreOpenSelectsThanConnections_AreAllRead` | a run has one open answer; many runs at once, more than the pool has, are all read (112) |
| `APoolHeldByOthers_StopsWithAnError` | held by statements that are running, not by answers (119) |
| `SelectReadingTests`' summary | says 112 instead of one connection for a run |

New ones: a new connection to a file says `normal`, and after the setting is changed the same connection says `full` at its next save; a select, a write by another connection, then a second select in the same goal that sees it; a view with no end that nobody reads, at the goal's end; a stop between two rows and then a read on; the same id asked for from two request apps at once; the mark and the work both undone when the step fails.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

Nine plang tests are built and green after this run: `insert/TheIdAndTheRowComeBack`, `insert/TypesComeBack`, `insert/AStatementInAValue`, `select/CountIsANumber`, `select/NoRowIsEmpty`, `select/ContainsInWords`, `select/InAList`, and two new ones the coder writes: `Setup` alone, with a table, a row and a file, started twice; and a step that sets `%!db.setting.synchronous%` to `full`, then an insert and a select. `select/WordsBecomeSql` waits for run 6, since the writer can't see the tables before it.

If a step builds wrong, read the whole prompt first. Say how many of the steps built right the first time. A `.pr` is never edited by hand.

## Codeanalyzer

- The bench's parts `db`, birth and request, against run 3's row. What an action adds to an insert and to a select, told by its parts.
- `handle`, `connection` and `list` under `code/sqlite/` read whole: 112 should have made them smaller.
- `goal/setup/this.cs` and what is changed in `call/this.cs` and `Launch` read whole. `call` is in the locked core: no new member there.

## Security

- The file: its folder, the link beside it, and that a `select` makes none.
- The table with the marks: every way to reach it.
- `create` outside `Setup`: a called goal, an event's goal, a goal somebody sent named `Setup`.
- `json_each`: what else that function opens, since it's now used before the authorizer is set.
- The five seconds (113) against a view with no end, and with very large values.
- Ids: two processes, and many request apps at once.

## Tester

Break each numbered point in turn and see a test go red. In particular: an answer that isn't read before the next select; a mark saved without its work, and work without its mark; a second counter for ids; `in (@ids)` that finds nothing and says nothing; a frame that disposes nothing.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
