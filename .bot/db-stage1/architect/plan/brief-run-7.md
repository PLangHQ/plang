# Run 7 of stage 1: data sources in a running program

A program has more than one database: `create data source` says what one is, `set data source` picks it for a goal and all it calls, and a user's database is made and set up by the first write to it. For everyone in the chain: coder, codeanalyzer, security and tester. The builder isn't in it. The branch isn't finished after this run, so nothing is merged, and docs and the auditor aren't in it either.

**Read first:** `start.md` beside this file, "Data sources" and "Setup is written" under stage 1, and its tests 13 to 14c, 16b to 16d, 17c to 17h, 18d, 20b, 20c, 21 to 27b. The decisions are in `../summary.md`; for this run 9, 23, 24, 28, 31, 32, 40 to 45, 55 to 69, 89, 90, 96 and 112, and new are 153 to 161 and 163. Run 6 is read by the architect and stands.

**Not here:** all the build says about data sources is run 8 (153): its checks, its warnings, the words the llm is taught, and the plang tests under `test/plan/db/module/db/source/`. Until then a build refuses a `create table` in `UserTables`, so this run is C# alone, as run 2 was. Transactions are stage 3.

What is marked *(run)* was run by the architect on the SQLite plang ships (3.53.3) through ctypes, not through C#.

## What the developer sees

```plang
Setup
- create data source users/%user.id%, setup goal UserTables

UserTables
- create table orders, columns: product(text, not null)

AddOrder
- set data source users/%user.id%
- insert into orders, product=%product%
- select * from products in data source data, write to %products%
- call Receipt
```

- The first insert for user 5 makes the file, runs `UserTables` on it, and adds the row.
- `Receipt`, in whatever file it lies, is on `users/5` too. The goal that called `AddOrder` is on what it had before.
- A `select` for a user nobody has written for finds nothing and makes nothing.
- An id such as `../7` is a folder of its own inside `.data/.db/users/`; an empty one stops the step.

## Coder

**The actions**

1. **`db.source`** (`create data source`): `Name`, `Path`, `Kind` (`sqlite` when it isn't said) and the setup goal. **`db.set`** (`set data source`): `Name`. Every other db action gets `Source`, the name of a data source, left out when the step says none (96). Each new one gets its one-line `.description.md` now, since the decider is offered every module; notes and examples come in run 8.
2. **`create data source` runs only as `Setup`'s own step,** and is refused elsewhere as `create` is. It writes a row in the app's store and nothing else: no file, no folder, and the steps after it in `Setup` stay on `data`. `data`, `main` and `temp` are refused as names, and so are a variable in the path and a kind that isn't loaded.
3. **The row is the data source itself, written by its own tags** (41; pattern 1), with its name as written. It's kept under its written parts, so a step whose path is changed takes the old row's place, and there is still one row. One that another's name could also be (`users/5` beside `users/%user.id%`) is refused, since they'd be two with one file (67).
4. **The app's data sources are one list, loaded by the first who asks.** A program that names none never reads it. One that `create data source` writes is seen at once in the same process. A request app doesn't read it again, and a sub app in a folder of its own never has its maker's (69). No new member on `app`. Where it lives is yours to find; say what you chose and why.

**The name**

5. **A name is parts with a slash between, and a variable is a part of its own** (154): `users/%user.id%`, `%company.id%/%user.id%`. `user-%id%` is refused: with `%a%-%b%`, the pairs `1-2`, `3` and `1`, `2-3` would be one folder. An empty part, `.` and `..` written out are refused.
6. **A step's name finds its data source part by part.** Written parts are compared in lower case. Where `Setup` has a variable, what the step has there is a value, whether it stood in a variable or was written out: `users/%id%`, `users/5` and `users/aB` are all found by `users/%user.id%`. A value is one part whatever is in it: `5/x` never becomes two. None found stops the step and says which data sources there are.
7. **A value is a text, a whole number or a guid, 1 to 64 characters** (23). Not set, empty, a secret, a yes/no, a date, a list or a dict stops the step, before any folder is made. It's judged by `View.Send`'s rule for a secret, never by its text `****`.
8. **How the parts become a folder is SQLite's own** (31): `.data/.db/users/5/data.sqlite`. Small letters, digits, `_` and `-` stand as they are; anything else is `~` and a code, small letters and digits, so that no two values get one folder. `con`, `nul`, `com1` and Windows' other device names are coded too. A folder's name that comes out longer than 255 bytes stops the step as a too long value does.
9. **The program's own database stays where it is:** `data` at `.data/.db/data/data.sqlite`, and what a step on it costs stays what it was.

**Which one a step uses**

10. **The one it says, else the nearest set on the call stack, else `data`** (61). Asked by the action's data source when the step runs, never put anywhere beforehand.
11. **`set data source` lies on the nearest frame outward that is a goal's, or that binds names of its own** (155): a loop's item (`call/binding`) and a task's first frame (`call/isolated`) are such frames, and a goal's isn't the nearest there. On the goal's frame alone, two items of `foreach %users% in parallel` would share it, and one user's rows would go into the other's database. So in a loop it holds for that item's turn, and after the loop the goal is on what it had.
12. **It lies there with the step it was said in,** and who looks outward takes the last one said before the step it comes through (89). A goal called in parallel then never sees what its caller sets later. In a loop each item has a frame of its own, so the same step said again replaces nothing.
13. **It's kept in the frame's `property`,** which a snapshot holds, so a goal that waited for an answer goes on where it was. What is read from it goes through 6 and 7 again, since a program can write there. **Asking a frame for its `property` makes one** (`call/this.cs:35`), and most frames have none: the walk must not make any. Do it through what is there, or by making the list's own dictionary at its first write; a new member on `call` is a question.
14. What it holds is the name with its values as they were when `set` ran, and which data source it is, so a step after it looks nothing up.
15. **An event's goal** is on the data source of the step it ran for. **A goal called on another actor** is on `data` (69): `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer, so its name and what it asks change. **A sub app** begins on its own `data`.
16. **`set data source` as a step of `Setup` is refused** (158), and the error says to name it in the step: `in data source …`. A step's mark is its words, and `insert into log, line="x"` in `Setup` after a `set` would have the same mark as the same words in the setup goal. An `insert … in data source users/5` in `Setup` is fine, and its mark lies in that database.

**The database**

17. **The provider remembers a database by the app and the data source,** where it's by the app alone today (`_name` in `code/Sqlite.cs`). Without this a second data source gets the first one's file.
18. **Opened through the gate, as today,** and looked at again right before SQLite opens it. A folder in between that is a link is refused, also one put there while the database is in use, at the next open. When the file isn't there but one with capital letters is, the step stops, says to rename it, and makes nothing (28).
19. **A given path** goes through the gate as any file step's does, for writing. `create data source` asks already, so a refusal is said in `Setup`. A path into `.data` is refused, whichever `.data` it is, also through a link and through `..`.
20. **A data source with no setup goal is somebody else's database: plang never makes its file** (159). When it isn't there, a read and a write both stop and say so.
21. **What nobody uses is closed.** Each user has a database, so there is a limit on how many are open at once, and when one more is opened, the one used longest ago that nobody is using goes (160). No timer. Measure what an open one costs in memory and files, and choose the limit from that. One that is closed is opened again by the next step, with nothing noticed.

**The setup goal**

22. **It runs when the database is first written to,** with a variable in the name or without (57). When the database is there, the steps in it that haven't run on it run before the first step that uses it, a `select` too. Whether all have run is asked of a database once while it's open, not at each step.
23. **All of it is saved together or nothing is** (59, 156): one transaction on one connection. `drop` runs with foreign keys off (134), and `pragma foreign_keys` does nothing inside a transaction. `sqlite3_db_config` with `SQLITE_DBCONFIG_ENABLE_FKEY`, which you use already, does: off, `drop`, on, all in the same transaction, left the other table's rows alone, and an insert after it was checked again *(run)*. An undo afterwards brought everything back *(run)*.
24. **Its run lies on the call stack and has the connection** (66). A step under it on the same database, the setup goal's own or one in a goal an event runs, uses that connection and never starts the setup again. A step on another database uses its own. A task that is still running when the setup has ended takes a connection as any step does.
25. **Only the setup goal's own steps create, alter and drop there** (60). An ordinary `call UserTables` stops at its first `create table`, and so does an event's goal meanwhile, as in `Setup` today.
26. **Its variables are the ones in the name, with the name's values, as text** (65, 157): `%user.id%` is `5` as text, whether the name came from a number, a text or was written out, so the first one to come doesn't decide the type. The person who is signed in is never seen there. The column's declared type makes it a number where it should be one.
27. **Two that come at once:** one sets up, the other waits, and finds it done. **Waiting for the place to write ends after five seconds** with `DatabaseBusy`, as waiting for a connection does. Today it has no end (`Turn`, `connection/list/this.cs`), and two setups whose events write in each other's databases would wait for ever.
28. A step in it that fails stops the step that came to the database, with the setup step's own error whole. It's tried again at the next use.
29. **A `select` or a `query` where the file isn't there** runs on a database in memory made for that step by the setup goal, inserts too, and thrown away when its rows are read (45). It's never shared between two steps or two names. Each read looks for the file anew, so the first write is seen by the next read. The other db actions write, so they make the file.
30. `goal/setup/run` is Setup's run today, and its marks are kept partly in the app's store. Make it serve both without asking "which of the two am I": the one who keeps the marks is handed to it. **The provider knows no goals, and the data source knows no SQLite:** the data source has the setup goal, and the database does work whole, or not at all.

**Errors and reading**

31. **A table the data source doesn't have stops the step, and the error names the data source that has it** (62) and how to say it: `in data source users/…`. Asked only when a step has failed. Prepare the same SQL on each of the others, `data` too, as its setup goal's `create`, `alter` and `drop` make it, which `database.build` does for a build today: one where it fits is the answer. So no error text is read, and nobody's database is opened for it.
32. **Rows nobody asked for are read for five seconds or 256 MB, whichever comes first** (161), and then as 113 says. A view in somebody else's file gave 3 GB in 0.7 s (security, v7).
33. **A run still has one open answer, whichever database it's on** (163): before any db step the answer left open is read to its end, as `Take` does today. Nothing to build but a test, a select half read on `data`, an insert in `users/5`, and then the rest of the rows.

**In a test** each data source is in memory by its own name, shared by the apps of one test, and is there only after its first write, as a file is.

**Fast** (97)

- A step on `data` in a program with no data sources costs what it does now, time and bytes. Say what the walk costs with ten frames.
- An insert and a select by id on `users/5`, already open and set up, beside the same on `data`.
- The first write for a new user: the file, a setup goal with two tables and an index, and the row. The first read for one nobody has written for, beside the 0.3 ms SQLite alone takes.

**Tests.** These turn green: all of `DataSourceStackTests` and `DatabaseFileTests`, the two left in `SetupRunTests`, and the two stubs in `ProviderTests`. The 18 stubs in `BuildCheckTests` are run 8's, the two in `SelectReadingTests` stage 3's.

New ones, seen red first:

- a loop side by side over two users, each item sets its own and inserts, with a wait in between; a loop one after another whose item sets its own and calls a goal in parallel that writes late; after a loop, the goal on what it had
- `user-%id%`, and `%a%/%b%` with values that look alike when put together; `users/aB` written out and as a value, one folder; `users/ab` another
- the walk makes no `property` on any frame
- two data sources in one app, whose steps come in turn
- more users than the limit, one after another and at once: all rows are there, and never more open than the limit when nobody uses them
- the setup goal: a `drop` in the middle and a failing step after it; two new users at once; two processes on one new user; two setups whose events write in each other's databases; a step added later, with a `select` first; its `%user.id%` from a number, a text and written out
- a setup goal's step and one of `Setup`'s with the same words, on the same database
- 31 with the table in one other, in two, and in none
- a view with large values that nobody reads, at the goal's end

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name. `scratchdb/` stays where it is until Ingi has said what becomes of it, so `NoBuiltGoalIsRefused` is red there; never `git add -A` in that clone.

## Codeanalyzer

- The bench's parts `db` and `request`, against run 6's rows: `data` must not have moved. New rows for a user's database: open, first write, first read.
- `source/`, `code/Sqlite.cs` and `goal/setup/` read whole. Who knows what: the data source no SQLite, the provider no goals, `call` no data sources.
- `call` is in the locked core: no new member there, and none on `app`.
- No timer, no list filled at start, and nothing put on a frame by anyone but `set data source` and the setup's run (pattern 11).
- No new "is it a dict, a list, a table?" (105).

## Security

One user must never reach another's rows. In particular:

- 5 to 8: any two values, any two names, that give one folder; what a path, a link, a device name or a letter in another form does.
- 11 to 14: every way a step can be on a database nobody chose for it: parallel, loops, events, `ask`, a snapshot somebody changed, `property` written by a program, tools an llm calls, another actor.
- 24 to 29: a row or a value from one user's setup in another's; a setup goal that never ends, or waits for another.
- 18 to 20 and 32: a file somebody else made. Its triggers and views run and are held to the same list as the statement, inside that file (the plan, under events). A `delete` trigger that deletes from another of its tables is let through; is that all it can do?
- 21: a thousand ids from a thousand requests, read and written.
- When a user's folder is deleted while the program runs, what the next read and the next write do. Say what you find; it isn't decided.

## Tester

Break each numbered point in turn and see a test go red. In particular: `set` on the goal's frame alone; the app alone as the key (17); a setup saved step by step; the signed-in user's id in the setup goal; a database in memory kept for the next read; a limit that closes one in use; a value that stands uncoded.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
