# db: the log

The plan is `plan/start.md`. Stage 1 is worked on `db-stage1`, cut from runtime2 c8e643a0e; the plan and this log came from the branch `db` (6a95b9625) and live here now. Built on planghost.

| Stage | Status |
|---|---|
| 1 SQLite | the design is done overall (Ingi, 2026-12-29). Security has passed it at bce0a0db3 (up to 84). The tests are written (dc189092c) and read by the architect. Built in nine runs (92, 101, 109, 111, 153, 175). Run 1 passed its reviews 2026-12-29 (029762a96), run 2 2026-12-30 (1255de5a5; its production code is 42b6bb0f9) and is read by the architect; run 3 (`row`) the same day (a75c28436) and is read too. Run 4 (`Setup`, `insert`, `select`: a program with a database) passed the same day too (316740750; its production code is a3566b988) and is read. The codeanalyzer's bench (`plan/brief-bench.md`) is done (cf5ea908b) and read. Run 5 (the other actions, a whole list or a form) passed 2026-12-30 (9b277ef6f; its last production code is 74d605da5) and is read. Run 6 (the build knows the tables) passed the same day (05887d55b; its last production code is b4a392e26) and is read. Run 7 (data sources in a running program, `plan/brief-run-7.md`) stopped the same day at 24be478b6 with a question, answered in 169 and 170. Its end (`plan/brief-run-7-end.md`) stopped after five rounds at 1e0bf3532: codeanalyzer v28 and security v13 passed it, and tester v28's one finding, the row ids, is first in run 8 (174). It is read. Run 8 is `plan/brief-run-8.md`: row ids, how many databases are open, and `db.remove`. Run 9 is the build on data sources (`plan/brief-later.md`) |
| Events on tables, after 1 | gone through with Ingi 2026-12-29 (70 to 74, 81, 85); passed by security |
| 2 Columns, SQL from a file or a variable | pending |
| 3 Transactions | pending; five points not gone through with Ingi |
| 4 Other databases | the last step; PostgreSQL first (84) |

| # | Decision | From |
|---|---|---|
| 1 | The database module is the first of the new modules, the web server after it; both on planghost, with a builder there | Ingi, 2026-12-28: "We can start with DB module first, it's fine" |
| 2 | v0.1's concept and none of its code | Ingi: "The code in 0.1 is absolutely horrible, but the concept is good" |
| 3 | The SQL is checked at build, for SQLite in a database in memory; setup files are part of it | Ingi: "We validate the SQL on build using DB local SQLite in memory. We need to do the setup files" |
| 4 | The columns of a table can be asked for, and other databases can be used: SQL Server, MySQL, MariaDB, Oracle | Ingi: "We need to be able to query which columns are in the tables, and most important ... other databases" |
| 5 | Each database's provider checks its own SQL | Ingi: "Each database needs to know how to validate the SQL statement" |
| 6 | A step can name its data source. A database for each user is the pattern plang recommends, never a requirement | Ingi: "it needs to be able to find that data source" |
| 7 | `select`, `insert`, `update`, `delete` are actions, `query` and `execute` take other SQL | Ingi: "it's very well defined which is select, which is update, and so on" |
| 8 | `create`, `alter`, `drop` are actions | Ingi: "create, alter, and drop is the right actions" |
| 9 | `Setup.goal` is the data source `data`, and `data` is the default. The name of a data source is its folder under `.data/.db/`, or a path is given | Ingi |
| 10 | `set data source …` holds for what comes after it. That it holds for its goal and the goals of the same file it calls, not for other files, is the architect's | Ingi: "at the top we would say set the data source ... and then after that it just uses that one"; the architect, told to Ingi |
| 11 | A transaction ends with its goal, and can be over several data sources | Ingi: "When the goal ends, it should end the transaction" |
| 12 | Over several SQLite files the fast mode is used, though a crash in the middle of a save can leave one file without it. The docs say so | Ingi, asked: "Yes, it should be fine" |
| 13 | The step says what is meant, and the builder writes the SQL: `select everything from user where the age is larger than 10` | Ingi: "the builder should fix the SQL from the user" |
| 14 | `upsert` is an action; a whole list is inserted at once; `return 1` gives the row, or the value itself when it's one column | the architect, from v0.1; Ingi, 2026-12-28: "I agree with that", "That's really, really nice" |
| 15 | `update` that changes no row stops the step, `delete` doesn't | Ingi, asked: "Keep it for update and let's not have it for delete" |
| 16 | A setup step that fails is loud. A table or column that is there already is only a warning | Ingi |
| 17 | SQL in a file of its own, read when the step runs: a change to it needs no new build | Ingi: "It just changes the SQL file. That's really, really good" |
| 18 | SQL out of a variable, with a list of the tables it may touch; an update from what was sent, with a list of its fields | Ingi: "Yes, so we need that", "that's good" |
| 19 | `on rollback call goal X` belongs to `begin transaction` | Ingi |
| 20 | The history of every change isn't in this branch: runtime2 will do it differently | Ingi: "let's wait with that" |
| 21 | `contains` in words for `like`. An escape character is asked about | Ingi: "either, like you do there, where name contains apple, or we have some escape character" |
| 22 | **Every table has `id`, and no setup file says so.** plang makes it, a snowflake | Ingi, 2026-12-28: "ID column is always there" |
| 23 | A variable in a data source's name is a text, a whole number or a guid, written so that no two values give the same folder; anything else stops the step | security's read of the draft; the architect |
| 24 | Reading a database that isn't there finds nothing and makes nothing; the first write makes it. Security wanted only `create data source` to make one; that would put a step in every program that has a database for each user | the architect, told to Ingi |
| 25 | SQL may do what a short list says for each action, asked of SQLite's authorizer, at build and in Setup too; one statement at a time | security; the architect |
| 26 | A database's error becomes plang's own by its code, never by its text | security; the architect |
| 27 | Not taken from security's read: a time limit on a transaction of its own (a step has one, and the build warns), and a mark on ids that came from a request (it belongs with `from-outside`) | the architect |
| 28 | A data source's name is always lower case, and so is a path that is given; whoever brings a database of their own renames it. My exception for a file that is there already is dropped. One that is there with a capital letter stops the step and says so (the architect) | Ingi, 2026-12-28: "force lowercase on the plang level", "So always lowercase" |
| 29 | An insert or an update of a whole list or a form says which columns it writes, and from which field: `insert %form% into users, name=fullName, email=netfang` | Ingi, 2026-12-28 |
| 30 | An escape character for `%` in all of plang, in a branch of its own; `contains` in words stays the usual way | Ingi, asked |
| 31 | The rules for a database's name and path are the SQLite provider's; another provider has its own | Ingi, 2026-12-28: "that's a different code provider, so he can do what he likes" |
| 32 | A capital letter in a variable's value in the name (a user's id) is written as a code in small letters: the name is lower case (28), and two users whose ids differ only in capitals don't share a database | the architect, for security; told to Ingi 2026-12-28 |
| 33 | A goal that says `begin transaction` is saved whole or undone whole, also when it joins another's: its failure undoes its own part when the caller handles the error | the architect, writing the tests, 2026-12-28; not gone through with Ingi |
| 34 | A transaction takes the place to write when it begins, not at its first write | the architect; the same |
| 35 | A parallel call that writes to a database whose transaction is open around it stops with an error, since the two would wait for each other for ever | the architect; the same |
| 36 | A goal can't wait for a person's answer with a transaction open | the architect; the same |
| 37 | A step on a data source outside the transaction is saved at once, and the build warns | the architect; the same |
| 38 | Every provider goes through the same tests, and those that need a server run apart from the usual full run | the architect, 2026-12-28 |
| 39 | How SQLite keeps an exact amount is a note in the plan and no more | Ingi, 2026-12-28: "it's not a concern now" |
| 40 | `create data source` and `set data source` are two actions, `db.source` and `db.set`. `db.create` stays SQL's own; he asked about `db.table` for a table and `db.create` for a data source, and kept these | Ingi, 2026-12-29: "Creating is another thing", "let's keep the naming in the way we decided. db.source it is" |
| 41 | The app's data sources are a list in the system database, the app's own store, written by `create data source` at the app's start | Ingi, 2026-12-29: "a list of data sources somewhere stored in systemdb" |
| 42 | The build makes the data sources and their tables itself, in memory, and checks all SQL against them, as v0.1 does | Ingi, 2026-12-29: "This is what 0.1 version does" |
| 43 | A setup file whose data source has a variable in its name runs when a step first writes to that database | Ingi, 2026-12-29 |
| 44 | Each database remembers which setup steps have run on it, each by the hash of its text, and when. A step can be added between others. A changed one is a new one; equal ones are told apart by which of them it is | Ingi, 2026-12-29: "we should know each setup step, what has run"; the last two the architect, told to Ingi |
| 45 | A `select` on a database that isn't there runs on an empty one in memory, made for it and thrown away; a live database is otherwise always a file. A `select` on one that is there runs the setup steps it lacks first | Ingi, 2026-12-29: "let's go with the one in memory"; the last the architect, told to Ingi |
| 46 | Setup files: `/Setup.goal` or `/setup/Setup.goal` for the main database, and one in `/setup/` for each other data source, whose first step is `create data source` | Ingi, 2026-12-29: "I think we need to keep that" |
| 47 | Both main setup files at once, a second `create data source` in a file, one outside Setup, and two names with the same written parts stop the build | the architect; all but the last told to Ingi |
| 48 | Setup is started by the app's start, before its goal. Nothing starts it today, though the plan said it ran (read, and run on c8e643a0e). A sub app on its maker's folder doesn't run it again | the architect; the first told to Ingi |
| 49 | The data source says its kind, and holds its database; the actions have no `[Code]` slot, which gives the whole app one default | the architect, told to Ingi 2026-12-29 |
| 50 | A setup file whose name has a variable holds only db steps and reads only the variables in its name, which get their value from the name that is used, never from the goal that happens to use it first | the architect |
| 51 | What `set data source` set is looked for outward through the frames of the step's own file. A goal reached with two is checked against both at build | the architect |
| 52 | The app store's `setup` table, `IsExecuted`, `Record`, `IsTolerableError` and `context.Setup` go | the architect |
| 53 | SQLite's authorizer is run from C# before anything is built on it | the architect |
| 54 | A setup step that has only moved is no change, and gives no warning | the architect, from 44 |
| 55 | `create data source` names the goal that makes its tables, and all of them are in `Setup`. The goal has any name and lies anywhere | Ingi, 2026-12-29: "we can define the goal that creates all the tables and columns and such", "we can call the other goals whatever we like" |
| 56 | Each step in `Setup` runs once in the whole life of the app, however often it restarts, whatever kind of step it is. What should run at every start is in `Start` | Ingi, 2026-12-29: "one execution in the lifetime of the application itself" |
| 57 | A data source's setup goal runs at the database's first write, the same with a variable in the name or without | Ingi, 2026-12-29: "Maybe it's not good to have separate logic, so maybe it should be created on first use"; the architect |
| 58 | That a setup step has run is kept where it did its work: a db step in its database, any other in the system database | the architect |
| 59 | A step that fails in `Setup`: what ran before it stays, and the next start goes on from it. In a data source's setup goal nothing of that run is saved | the architect |
| 60 | `create`, `alter` and `drop` run only in `Setup` and while a database is being set up. The folder `/setup/` says nothing any more, apart from `/setup/Setup.goal` | the architect, from 55 |
| 61 | **`set data source` holds for the rest of its goal and every goal it calls, in whatever file, along the call stack. When its goal ends, its caller is back on what it had.** A goal that wants another says so in the step | Ingi, 2026-12-29: "It's any goal that it calls", "It's all about the call stack of the execution" |
| 62 | The build judges a goal by what it says itself, since it can't know who calls it. A goal that says no data source: its SQL has to fit one of them, and a table that is in more than one gives a warning that names them | the architect, from 61 and security's F1 |
| 63 | The name gets its value when `set` runs. A goal called in parallel, or on another actor, has what held when it was called | security; the architect |
| 64 | The authorizer's list belongs to the statement: set before every prepare, everything refused in the pool, no prepared statement used under another action's list | security |
| 65 | Every data source's setup goal, with a variable in its name or not, holds only db steps on its own database, and reads only the whole paths in the name | the architect, from 57; security |
| 66 | The run that sets up a database lies on the call stack: a step under it takes part and never starts it again, and only the setup goal's own steps create, alter and drop | security; the architect |
| 67 | `create data source users/5` beside `users/%user.id%` stops the build. A value in a name has at most 64 characters, and Windows' device names are coded. A path may not lie in `.data`. A kind that isn't loaded is never loaded | security |
| 68 | The builder is to know who calls a goal while it builds it, in a branch of its own. The orchestrator has the message, and Ingi talks to them about it. It replaces 62; stage 1 doesn't wait for it | Ingi, 2026-12-29: "the builder needs to be more context aware when it's building"; that stage 1 doesn't wait is the architect's |
| 69 | A sub app never has its maker's data source. An event's goal has the one of the step it ran for. A goal called on another actor is on `data` until the frames can lead back to its caller | security; the architect |
| 70 | The `.pr` of a db step says which table and columns it reads, updates, inserts into or deletes from. A star is every column, and the `.pr` doesn't name them | Ingi, 2026-12-29: "I would love for the PR file to contain which columns are being updated or being used", "If there's a star … It's just every column". That the database says it and not the llm is the architect's, told to Ingi |
| 71 | An event can be bound to a table or to a column in it: updated, inserted, deleted, selected | Ingi, 2026-12-29. Being designed (77) |
| 72 | A column is updated when its value changes, not when a step writes the same value again. The database compares, inside the update, with no select first: in SQLite a trigger on plang's own connection, made only when an event listens (the SQL run in Python, not through plang) | Ingi, 2026-12-29: "yes, only when it's updated"; how is the architect's, shown to Ingi |
| 73 | The event's goal runs once for an update, with a list of the rows that changed. One row is a list of one, so `%user.name%` works on it as it is | Ingi, 2026-12-29: "we should just send a list of all that is updated" |
| 74 | `%user!old%` is the row as it was before the change, `%user%` as it is now | Ingi, 2026-12-29: "I think that's an excellent idea. Exclamation point old is good" |
| 75 | **A select's answer is the type `table`, as a csv is. A dot is always a column, and the table's own names are read with `!`** (`%order!count%`, `!first`, `!last`, `!random`, `!all`), with no way round: `%order.count%` with no such column is an error. In stage 1, and built first | Ingi, 2026-12-29: "Yes, let's do it now. You can decide in which stage you do it"; the stage is the architect's |
| 76 | `table` is a kind of `list`, so every list step takes it; `.headers` becomes `!column`, each a name and its type, and `.rows` goes. What it writes in plang's format stays | the architect; `!column` from item-doors 39 |
| 77 | Events on tables are a part of their own, built right after stage 1. The `.pr`'s tables and columns are in stage 1. A step that reads every column of a table says just that | the architect, told to Ingi; the last from 70 |
| 78 | An event that names no data source is for every one that has the table; a setup goal's steps start none; rows deleted along with another start theirs; a `before` event gets the step's options | the architect |
| 79 | A select's rows are read when they're asked for. `!count`, `!last`, `!random` and `!all` read the rest when they're asked, and nothing is set beforehand | Ingi, 2026-12-29: "only count the rows if somebody asks for it. So it has to be lazy, like everything" |
| 80 | The step reads the first row, so SQL that fails does so in its own step. What is left is read before the same transaction changes anything, and at the goal's end: the table is as it was when the step ran | the architect, from a run in Python; told to Ingi |
| 81 | In a transaction an event's goal runs after it has ended and is saved. What is undone starts nothing | Ingi, 2026-12-29: "it should be after the transaction end" |
| 82 | A `before` event and an event on a select run at once, also in a transaction: the first can stop it, and a read isn't saved or undone. A goal that fails after the save can't undo it | the architect, from 81 |
| 83 | A table and a column are items with moments: `%!db.table["users"].column["phone"].on.update%` | the architect |
| 84 | PostgreSQL is the first other database, to prove that the module works on more than one. It's the last step, when everything else works | Ingi, 2026-12-29: "Just to prove that it works on multiple databases", "the last step of everything after everything is working" |
| 85 | A database that can't give the old values still starts the event, without them. It then runs at each write to the column, since nothing says whether the value changed, and no warning | Ingi, 2026-12-29: "we would just send the event, without that information", "maybe it changed, maybe it didn't. Doesn't really matter" |
| 86 | Plang's trigger and its table have names a program can't know or reach, are put on a connection when it's taken from the pool, and are gone before it goes back | security |
| 87 | A `before` event guards every way the app has, asked of the database. `insert or replace` on a table with a `before delete` event is stopped by a trigger, and the error says `insert or update` | security found the hole; the guard is the architect's, run in Python |
| 88 | One connection for each data source in a run, a call in parallel its own. Waiting for one ends with an error | security; the architect |
| 89 | A goal's frame keeps each `set data source` in its `property`, with the step it was said in, and a step that looks outward takes the last one said before the step it comes through. So a goal in parallel never sees a later one, and a saved run has them, with no new member in the core | the architect, from reading `call/this.cs`; not run |
| 90 | What lies on a frame is disposed when the frame ends. An open answer reads its rest there, and the run's connection goes back to the pool | the architect, from Ingi's word on transactions, 2026-12-28: "dispose method should close the transaction if it's open" |
| 91 | A warning while `Setup` runs is a line on the running actor's `error` channel. The `warning` type is the build's | the architect; test-designer asked |
| 92 | Stage 1 is built in three runs of the chain, each reviewed. The chain itself, with nobody watching, is Ingi's choice | the architect; Ingi, 2026-12-29: "I think just all in one go" |
| 93 | The connection string to another database is asked of the person, never sent to the llm, tried, asked for again with the error when it doesn't work, and saved in the settings database | Ingi, 2026-12-29: "It never sends that connection string to the [LLM]. It just runs test on that connection string to see if it works. If it doesn't work, it gives error and asks for it again. We then need to store that connection string somewhere in the settings data"; that the secret in it is marked as sensitive: "when we come to it" for how |
| 94 | Only `create data source` asks for it, at build and in `Setup`; the error never shows it; it lies on the data source's row; one that stops working is kept | the architect, told to Ingi |
| 95 | runtime2 (8b03d0c29, with `equal-and-empty`) is taken in before run 1, which was stopped after a few minutes for it. It changes `list`, `table`, the surface golden and every assert, which run 1 would otherwise do twice | the architect; the news came from plang-architect through the orchestrator, 2026-12-29 |
| 96 | An action has `Source`, from the step or the call stack, and the data source has the provider, found by its kind's name in the code registry (`app.Code.Get<T>(name)`). Never a `[Code]` slot on the action: it gives the app's one default, before the parameters are read | Ingi, 2026-12-29, shown the C#: "Yes" |
| 97 | Fast is a rule for every run: a statement is prepared once on a connection and kept, by its SQL and its action's list (64 still holds); an answer's rows share their columns' names and positions; a value is made once; the bench gets a part `db`, beside SQLite alone. It starts in run 2, since the coder had built run 1 when it was said | Ingi, 2026-12-29: "Make sure coder thinks about speed, overhead, memory. Fast fast fast"; the ways are the architect's |
| 98 | `list.Of` ("a list of these rows, the same kind as me") is `internal`, so that `or` answers through it as `Where` does, instead of taking rows away one at a time | Ingi, 2026-12-29, after being shown what a table is and what `Of` does: "Yes" |
| 99 | `set %t.name% = …` on a table stays refused and names the row to write to; `if %t% is list` is false for a table and `is table` true, since a yes would change `type.Is` for every type | the architect; Ingi was told |
| 100 | The rows a list holds (`Held`, inside `list`) do the reading of an open answer, instead of a method on `list` that a second table class overrides, as the coder proposed: every list step already goes through them | the architect, after reading `list` |
| 101 | Stage 1 is built in four runs. Run 2 of the three was too large for one careful review, so it's cut in two: SQLite gives rows, fast, all in C#; then `Setup`, data sources, `create`, `insert` and `select` | the architect |
| 102 | The `dict` constructor that takes entries and where each one stands is `internal`, so that a select's rows, and a csv's, share their columns' positions. Only for the rows inside a table. The table itself is born through its type's `Create`, once, so an event on a table's birth runs | Ingi, 2026-12-29, after asking whether `type.Create` isn't what makes a plang value: "Yes" |
| 103 | Tried first in run 3, measured before and after, and kept only if it pays: a `dict` holds its entries through a private class of its own, as `list` does through `Held`, and a table's row holds one array of values and shares its names with the table. The first change to such a row makes today's form, for that row alone. The internal constructor of 102 then takes the row's array instead of entries and positions. | Ingi, 2026-12-30: "You can try it and see"; the way is the architect's |
| 104 | A table's row is a plang type of its own, `row`, built on `dict` as `table` is on `list`, so `dict` is no longer `sealed` (locked core; nothing else in it changes, 110). A dot on a row is always a column (`%row.count%` is the column `count`, or an error), and `!` the row's own. `if %row% is dict` is false. `!old` is an ordinary property on the row's data and is no reason for the type | Ingi, 2026-12-30: "it is different then dict"; "It is probably right to build on/inherit from dict and you .count example is actually most valid reason"; is dict false "is fine". Tried first in run 3, with 103 |
| 105 | Nothing built on this branch asks "is it a dict, a list, a table, a row?" and then does the value's work: the value answers. The 66 there are today are for a cleanup branch (backlog) | Ingi, 2026-12-30: "just don't continue the bad habit" |
| 106 | A table keeps a row as its array of values alone, and makes the `row` when somebody asks for it, as a list types what it stores raw. The row then gets the table's columns, never a link to the table, which would keep all its rows in memory. Changes 103: no stored row is an object any more. The architect had argued against making it at the ask, wrongly: a `row` is one small object, and a list that takes a table's rows asks the table for them | Ingi, 2026-12-30: "can we just load that when we request the row in plang, so we only get that info lazy style"; the way is the architect's, after reading `list` |
| 107 | `set %order.total% = …` on a row, when `total` is no column: it stays a `row`, with `total` as a column more in that row alone. Such a column has no table in the database. | Ingi, 2026-12-30, of three ways (a row, a dict, an error): "a" |
| 108 | A table takes a column it didn't have, from `set %products[0].total% = 5` and from `add` of a row with new names. It comes last, and the rows with no value in it are empty there. Reading a column that isn't there is still an error, in a row and in a table. The build can warn that a step sets a new column, once it knows a table's columns (stage 2). The refusal was run 1's, nobody had decided it | Ingi, 2026-12-30: "Why shouldn't we allow that?", then "To your question about adding new columns: yes" and "reading a column that doesn't exist should give error, but setting it doesn't need to, if it is an issue we could pipe it some warning at build time" |
| 109 | Stage 1 is built in five runs: `row` is a run of its own, before `Setup` and the actions stand on it, since the actions stand on what a select answers | the architect |
| 110 | `row` inherits `dict`, and `dict` itself isn't changed: only the word `sealed` goes, which C# asks for. The class inside `dict` that would hold its entries in two ways (103) isn't built. It isn't needed either: the memory is saved by the table, which keeps values alone (106), and a row that is asked for may cost what a dict does | Ingi, 2026-12-30: "we are not changing dict, just inheriting it, so it shouldn't "open" dict to anything". Run 3 was stopped after some minutes for it |
| 111 | Stage 1 is built in seven runs: 4 is `Setup`, `create`, `insert` and `select` on the main database, 5 the other actions, 6 the build, 7 data sources. Data sources come last, since what the build says about them stands on its check of the SQL. Ingi had been told six, with data sources after run 4 | the architect |
| 112 | Before a db step runs, the answer still open in its run on that data source is read to its end, before a select too. So a run has at most one, a connection is held only while a step runs or its answer is open, and no step sees old data. Not taken: a connection for each open answer. It saves nothing, since a table keeps every row it has read, and it costs connections | the architect, from security's finding in run 2 |
| 113 | Rows that nobody asked for (at a goal's end, before another step) are read for five seconds at most, and then the answer ends with an error to whoever asks for the rest. A stop between two rows stops only the one who asked | the architect, from security's and the coder's findings in run 2 |
| 114 | plang's own statements (begin, save, undo, the mark that a setup step has run) have a list no action has, and a connection that goes back undoes an open transaction | the architect; security |
| 115 | A `-wal`, `-shm` or `-journal` that is a link is refused by plang, not left to SQLite | the architect; security |
| 116 | The SQL of an insert names the id as `@id`, and plang gives it when the step doesn't. The provider makes ids, and sub apps find their maker's in the code registry, so a process has one counter | the architect |
| 117 | A list is one value, its json, everywhere, and `in` reads it with SQLite's `json_each`. No limit on its length, one statement for all lengths. A select that is given a list and doesn't read it so is refused | the architect; run in Python, not through plang |
| 118 | `contains` is `instr(lower(name), lower(@part))`. SQLite's `lower` knows only a to z, so `Þórður` isn't found by `ÞÓRÐUR`; asked about, and it stays so (167) | the architect |
| 119 | A pool has at most 16 connections. When all are out, the open answers of others are read to their end before anybody waits | the architect |
| 120 | Whether a setup step has run is asked of the database and of the system store. A db action marks it in its own transaction, and when none has, the system store does, so nobody asks whether a step is a db step | the architect, from 58 |
| 121 | `Setup` runs as the User actor, since it's the developer's own program | the architect |
| 122 | SQLite doesn't wait for the disk at each save (`synchronous` is `normal`, in WAL), so a power cut can lose the last saves. A setting makes it wait: `%!db.setting.synchronous%`, `normal` or `full`. Settings of every database are under `%!db.setting%`, never `%!db.sqlite.setting%`, and each implementation gets what it needs from there itself | Ingi, 2026-12-30, of two ways: "a as default but should be a setting"; "it should be db.setting....., just that each implementation needs to know how to get it"; the name `synchronous` is SQLite's |
| 123 | The storage from 106 stays: 100,000 rows weigh 20.6 MB instead of 48.1, and a select of them all takes 105 ms instead of 170. A `foreach` over them takes 84 to 91 ms instead of 73 to 75, since a row is made each time it's asked for; from about the sixth walk over the same rows the old way would win. A property or a signature on the row itself isn't kept by a table, only those on a value in it | the architect, from the coder's and the codeanalyzer's numbers |
| 124 | The type list the builder reads doesn't say `.count` of a `table` or a `row`, where it's a column | the architect, from the codeanalyzer |
| 125 | A csv with two headers of one name has the column once, and the last field wins | the coder; the architect |
| 126 | The database's bench is the codeanalyzer's. It writes one that measures what a program does (steps, a file, `Setup` at a start, many requests at once), after run 4 and before run 5; the brief is `plan/brief-bench.md` | Ingi, 2026-12-30: "there should be a bench for db"; what it measures and when is the architect's |
| 127 | `Sql` on the db actions is `[Implied]`: the build doesn't refuse SQL because the step says it in other words. The coder adds it, and run 6's check, which prepares the SQL, looks for a value written inside it | the builder's question; the architect |
| 128 | `return 1` writes `limit 1` in the SQL too, so the database looks for one row only (with an `order by` on 100,000 rows 4 ms instead of 29, Python) | the builder; the architect |
| 129 | A variable set in `Setup` stays in `Setup`: its step runs once, so the next start wouldn't have it | the coder; the architect |
| 130 | An `insert` that adds no row (`insert or ignore` on a taken name, an `insert … select` that finds nothing) answers empty, never an id that no row has. In `Setup` the step is marked, since it ran | the codeanalyzer; the coder; the architect |
| 131 | A list or a form is the action's `Row`, and `Field` says which field each `@name` takes its value from; `Value` holds what is the same for every row. A list answers its rows' ids in their order, a form one id. An `update` with a list stops, with nothing saved, when one of its rows changes nothing | the architect, from 29 and 15 |
| 132 | `upsert` is `on conflict do update … returning id`, with no column named after `on conflict`: SQLite takes whichever unique column or key is there, so the writer needn't know it. A table with nothing unique gets a new row each time, and the build has to say so (run 6) | the architect; run in Python |
| 133 | The provider gives SQLite a function, `snowflake()`, that makes the next id, so each row of an `insert … select` gets its own. Such SQL is `execute`'s | the architect, from 22 |
| 134 | `drop` runs with foreign keys off, so it never takes another table's rows with it, and a warning names the tables that still point to what is gone. SQLite deletes them with nothing said when the key says `on delete cascade` | the architect; run in Python |
| 135 | What a statement is, is told by the first thing it writes, and what a foreign key does along with it is allowed: `on delete set null` is an update under `delete` | the architect; run in Python |
| 136 | The table with Setup's marks is looked at after an `alter` and a `drop`, in the same transaction, since SQLite doesn't name it for every one of them | the architect, from the coder's note; run in Python |
| 137 | Each list given to a `select`, a `query` or a `delete` has to be read by `json_each`, not only one of them (117) | the codeanalyzer; the architect |
| 138 | `update`'s flag for "it's fine if no row changes" is `Optional`, false by default | the architect, from 15 |
| 139 | A root app's birth may grow by what the module's actions cost to register: some 10 KB for each action, 0.1 KB for each other class. Run 4's 48 KB are its three actions (30), 87 types (9) and, by the sample, its setting (5); run 5's seven actions will add about 70. A root app is born once in a process, and a sub app and a request app pay nothing for it (39 KB, as before). Making an action's catalog element at its first ask would take most of it away for all 142 of them; that's in the backlog, not here | the codeanalyzer's bench (cf5ea908b); the architect |
| 140 | The rows nobody asked for are still read at the goal's end (80, 113), though a goal that uses only the first of 100,000 then takes 107 ms: the variable lives on after the goal, and the one who reads it later must find the rows. `return 1`, or a `limit`, is how a step says it wants fewer | the codeanalyzer asked; the architect |
| 141 | What a step touches lies in the `.pr` in the `Sql` property's own `properties`: `{"table": {"users": {"read": ["name", "phone"]}}}`, with `read`, `insert`, `update` and `delete`. `["*"]` is every column, an empty list none. The `.pr` reads and writes such a bag today, so nothing is added to the core, the llm never sees it, and an answer can't claim it | the architect, from 70 |
| 142 | A statement that reads every column a table has says `["*"]`, whether it wrote a star or named them all. An insert's columns are found by renaming one at a time on the build's database and preparing again, so no SQL is read | the architect; run in Python |
| 143 | In a build a goal belongs to the nearest `Setup` up from its own folder. A folder with a `Setup.goal` that is never started as an app of its own is judged against tables that aren't there when it runs; known, and accepted | the architect, from the small apps in `test/` |
| 144 | The build's database is `Setup`'s `create`, `alter` and `drop` as they stand, so an answer that was refused leaves nothing in it. An `insert` in `Setup` is checked and not run | the architect, from 42 |
| 145 | A saved step is judged when its goal's turn comes, not when the goals are listed, since this build's `Setup` may have changed the tables. It's built again when its SQL no longer fits, or when it touches something else than its `.pr` says | the architect |
| 146 | SQL under `upsert` must also ask for an update, so `insert or replace` and `do nothing` are refused there. `update or replace` stays the step's own SQL, met by teaching and, with events, by 87 | security's finding; the architect |
| 147 | A name in `Value` or `Field` that the SQL doesn't use stops the build, and so does one the SQL has and nobody gives. It catches a `delete` that lost its `where`, which today takes every row and says nothing | security; the architect |
| 148 | The build looks at the SQL's text in two places only: `in (@ids)` with one name is refused, since SQLite answers the same for it as for `= @ids`, and a text the step doesn't have is a warning | the architect, from 127 |
| 149 | A name in double quotes that nothing has is an error, in the build and in the run. SQLite takes it for a text by default, so `select "nmae" from users` gave `nmae` in every row | the architect; run in Python |
| 150 | `insert or update` where nothing the step names is unique stops the build, unless it gives the `id`: it could never update (132) | the architect |
| 151 | The writer gets the tables through `build.table`, an action of the builder's own. `get columns` in stage 2, the check's errors and this one get them from one place in the provider | the architect |
| 152 | That 137 counts how often lists are read, and not which one was, is a known limit | the codeanalyzer; the architect |
| 153 | Stage 1 is built in eight runs: 7 is data sources in a running program, all in C#, and 8 what the build knows of them, with the teaching and the plang tests. One run with both was too large for one careful review | the architect |
| 154 | A variable in a data source's name is a part of its own between slashes: `users/%user.id%`, never `user-%id%`. With `%a%-%b%` the pairs `1-2`, `3` and `1`, `2-3` would be one folder. What a step has where `Setup` has a variable is a value, also written out, so `users/aB` is aB's and not ab's | the architect, from 23 |
| 155 | **`set data source` in a loop holds for that item's turn, and after the loop the goal is on what it had.** It lies on the nearest frame that is a goal's or binds names of its own (a loop's item, a task). On the goal's frame alone, two items side by side would share it, and one user's rows would go into the other's database. Elsewhere 61 and 89 hold as they are | the architect, from reading `foreach` and `call`; told to Ingi |
| 156 | A data source's setup goal is one transaction (59). `drop` turns foreign keys off and on inside it with `sqlite3_db_config`, since the pragma does nothing there | the architect; run on the SQLite plang ships, 3.53.3 |
| 157 | The variables in a setup goal are the parts of the name, as text, whoever came first | the architect, from 65 |
| 158 | `set data source` as a step of `Setup` is refused; the step says its data source itself. Else a step there and one in the setup goal with the same words would share a mark, and one of them would never run | the architect |
| 159 | A data source with no setup goal is somebody else's database, and plang never makes its file: when it isn't there, a read and a write both stop | the architect, from 55 |
| 160 | There is a limit on how many databases are open, and the one used longest ago that nobody uses is closed when one more is opened. No timer. The number comes from what an open one costs | the architect |
| 161 | Rows nobody asked for are read for five seconds (113) or 256 MB, whichever comes first | security's finding in run 2; the architect |
| 162 | A join written with `using (…)` or `natural` is refused by the build, which says to write `on`: SQLite doesn't say which columns such a join reads, and at times not even the table, so the `.pr` would be wrong and an event would miss it. Run 9 | the coder's finding; run by the architect on 3.53.3 |
| 163 | A run has one open answer, whichever data source it's on: any db step reads it to its end first. 112 said one for each data source. A table keeps every row it has read, so more of them would save nothing and hold more connections | the architect |
| 164 | `like '%apple%'` in a step stops the build, and the error says what to write: `like '\%apple\%'` or `contains apple` for the word, `contains %apple%` for the variable. Also when `%apple%` is set: the build can't know which was meant, and `like 'Pear'` with no percent signs finds only the names that are exactly that. Only a variable in quotes after `like`; `contains %apple%`, `name = %apple%` and `like %apple%` are the variable. Run 9 | Ingi, 2026-12-30: "you would have to escape the percentage sign. Otherwise, the build would fail". That it also stops when the variable is set is the architect's, and Ingi's yes: "it's fine to stop" |
| 165 | `execute` stays as it is: it takes `insert`, `update` and `delete`, also when the action of that name could do it | Ingi, 2026-12-30: "Let's not block it" |
| 166 | `starts with` and `ends with` in a `where`, and `does not contain`, `does not start with`, `does not end with`. Each means what it does in `if`, but for the letters outside a to z (167): upper and lower case don't matter, a `%` in the value is only a `%`, and a row with nothing in the column is one that doesn't. Taught to the writer, no new action. Run 9 | Ingi, 2026-12-30: "don't we need start with and ends with?", "Yes, add this"; the SQL run by the architect in Python, not through plang |
| 167 | Upper and lower case are what SQLite makes of them: the same for a to z, and `Þ` and `þ` are two letters, in `contains` and in 166's forms. plang gives SQLite no function of its own for it. SQLite has no setting that does it: only a build of it with ICU does, and the one plang ships has none (`ENABLE_ICU` is 0; run on 3.53.3). It closes what 118 left open | Ingi, 2026-12-30: "we'll just have SQLite do what SQLite does, unless we can define that setting at the SQLite level" |
| 168 | The key a cached answer is kept under, when the step names none, has the database the action is on: the data source and the values in its name, whether the step says it or it was set further out on the call stack. So `call LoadOrders, cache 5 minutes` after `set data source users/%user.id%` keeps one answer for each user, though a variable the called goal reads isn't in the key: nothing at the `call` shows that the goal reads a user's database. The data sources answer it through one member (the one that says which one an action uses), and `Fingerprint` asks it. A key the step names stays the step's own (`by "orders-%user.id%"`) | the architect, on security's v11 (finding 10); built in e3472c457, for the action itself, for `set` and for a call |
| 169 | A database whose file is deleted, or has another put in its place, while the program runs is as after a restart. A write asks SQLite whether the file it has open is still the one at that name (`SQLITE_FCNTL_HAS_MOVED`), and if not, the old one is let go: one with a setup goal is made anew and set up, `data` and somebody else's stop with `DatabaseMissing` (Setup makes `data`'s tables, and it runs when the program starts), and a file that was put there is opened. No write answers success and is lost. Only a write asks, so a read can answer the old rows until then. No step can delete the file, so it's done outside the program | the architect, on security's v11 (finding 11), which proposes to ask at reads too; what SQLite answers run on 3.53.3 on Linux by the architect, about 1.5 us a time through Python, beside an insert's 82 |
| 170 | `call Read, cache` whose goal picks its own database (`set data source users/%user.id%` in `Read`) is left as it is in stage 1. The key holds what a call passes, and not what its goal reads by itself: a file by `%user.id%` or a value in its SQL has the same fault, older than the branch, and the teaching says so. A fix for data sources alone would close one of three and leave a `cache` that caches nothing without a word. Which variables a goal needs from outside is a question of its own, for Ingi, on a small branch: `EachGoalHasItsAnswer` shows that every variable it names can't count | the architect; the codeanalyzer (v23) would have had an answer from such a call not kept |
| 171 | The coder's three from run 7 stand: the data source a step wrote in lies on its frames, so its events are on it; a retry works the name out again; a step of `Setup` whose data source has a variable has its mark in the app's store, so it runs once for the app and not once for each database | the coder, read by the architect |
| 172 | A step can delete a database: `delete data source users/%user.id%`. The person who runs the program is asked first and has to answer; `n`, no answer or nobody there stops the step, and nothing is deleted. Asked through `actor.Permission.Ask`: no variable a step sets and no event answers it, only the program's input, which a developer can make a goal of (`set input channel as Answer`). The data source stays, so the next write makes an empty one. `data` and a file somebody else made are refused. The action is `db.remove`: `db.delete` deletes rows and `db.drop` drops a table. Run 8 | Ingi, 2026-12-30: "Yes, we should be able to delete the data source … this should raise ask user … that he needs to answer", and of the name: "remove is fine"; how it's asked, what is refused, and that the data source stays are the architect's |
| 173 | Memory decides how many databases are open (instead of the 64 of run 7, 160). Up to 64, nothing is asked. From then on, each time one more is to be opened, plang asks how much of the server's memory is in use, by every program on it. While a fifth or more is free it's opened and none is closed; else the one used longest ago that nobody uses is closed for it, and nobody else waits for that. No timer. `%!db.setting.open.max%` gives the most that may be open; not set, memory alone decides. SQLite gets a limit of its own from the same answer. Run 8 | Ingi, 2026-12-30: "figure out dynamically how much memory we have … start with something, and then when it grows we can check the memory … and have some max connections in the settings"; of a quarter of it: "I feel like it's low … how much is being used? Isn't that the question?"; of leaving a fifth free: "Let's do that". The 64, SQLite's own limit and closing outside the lock are the architect's |
| 174 | A row's id has the time, ten bits by chance that a program takes when it makes its counter, and a counter that starts by chance under 2,048 in each new millisecond. Two root apps in one process, or two programs whose process numbers were the same modulo 1,024, gave the same id whenever both made a row in one millisecond. Not taken: one static counter for the process (no statics, and two programs would still collide) | the architect, from tester v28 |
| 175 | Stage 1 is built in nine runs: 8 is 172 to 174 in C#, and 9 what the build knows of data sources, with the teaching and the plang tests. Run 7's end used five rounds, so the runs are kept small | the architect |

## Security's read of bce0a0db3 (70 to 84; pass, nothing high)

| Condition | |
|---|---|
| E-C1 names, and `temp` refused | taken (86), row E18 |
| E-C2 refuse a file with triggers or views the app didn't make | not taken: old databases have them. They're held to the same list, and the docs say they run, which security gave as the other way. Row E19 |
| E-C3 the pool | taken (86), row E20 |
| E-C4 only the step's own data source, a sensitive column hidden | taken, rows E22 and E23 |
| E-C5 open answers | one connection for a run, and the wait ends (88), rows 35i and 35j. No cap on how many are open: they share the one connection |
| E-C6 `replace`, and tables that go along | taken, with a guard in the database (87), since SQLite doesn't name the row that is replaced; row E21 |
| E-C7 the docs | taken |
| A setting for how many rows are kept | under "Later" |
| PostgreSQL | taken, stage 4 |

## Security's read of 3b8130478 (61 to 67; nothing high)

| Point | |
|---|---|
| Stop the build at 62, don't only warn | not taken: a goal meant for two data sources couldn't be built. The warning holds until the builder knows who calls (68) |
| 1 the caller is back on its own, however the goal ended | taken, row 17e |
| 2 events take the step's data source | taken, in the docs too, row 17f |
| 3 a goal that goes on later | taken, row 17g; `../` in a name is in row 21 |
| 4 a sub app | it doesn't have its maker's (69), row 17h |
| 5 another actor | `data` until it can be the caller's (69) |
| 6 a table's name in a variable | `Sql` never holds one in stage 1; in stage 2 the step's own list decides at run |

## Security's read of 9bf967f1a (pass), and what became of each

| Finding | |
|---|---|
| F1 a called goal takes over the data source | Ingi decided it does (61). The quiet mix-up of two tables is met by a warning at build (62); its two other points are in (63) |
| F2 the authorizer on a pooled connection | taken whole (64), its test written first |
| F3 the setup goal in the middle of a step | taken, all five (65, 66, 67). Events: they run as anywhere, and take part (66) |
| F4 a folder for every id | the length, the device names, the read's open, the limit on open files and the guide's first lines are taken. A fixed limit on a file's size isn't: a number nobody chose would stop a program that works. It's under "Later" as a setting |
| F5 what the record of setup steps trusts | taken, all five |
| F6 `Setup` and create, alter, drop | taken, all four. A setup goal calls no goals, so the case of a goal it calls isn't there |
| F7 two databases called the same in a transaction | taken, stage 3 |
| Also: a long list in `in` | taken. A limit on the rows a `select` answers isn't: the step says how many it wants |
| Also: time and memory | the limit on a value's length is taken. SQLite's hard limit on memory isn't: it holds for the whole process, so plang's own store would hit it too |
| Also: ids can be guessed | in the docs |
| Also: parameters in debug | they're written as any value in debug, so a secret is `****` |
| Also: the build's llm; saved SQL is what runs | as the plan has it |
| Also: nothing in stage 1 closes a door | nothing to do |

## Replaced

| What | By | |
|---|---|---|
| A goal called on another actor "has what held when it was called" (63), and row 17d's "its caller's" | 69 | on `data` in stage 1 |
| "A table navigates by row and then column, never `%t.name%`" (the table type's own, held by `TableTypeTests`), and `.rows`, `.headers`, `.count` | 75, 76 | a dot is a column in the first row |
| "`db.select` answers the rows" as a plain list | 75 | a table |
| "For the goals of the same file it calls, not for other files" (10), and "the frames of the step's own file" (51) | 61 | every goal it calls |
| "A goal reached with two is checked against both at build" (51), and the build that stops when only another data source has the table | 62 | only in a goal that says its data source; else the step stops at run |
| Only a data source with a variable in its name has the rule about its setup goal (50) | 65 | all of them, since they all run at the first write |
| "The build connects to the developer's test database" as a rule of the module | 5 | it's one way a provider can do it |
| `db.execute` for create, alter, drop and index | 8 | |
| "The first step that uses `users/5` makes the database" (told to Ingi) | 24 | the first that writes |
| "The database counts up the ids" in the first draft | 22 | |
| `update … with %form%, allow name, phone` (18) | 29 | the columns are named, not allowed |
| An escape character is asked about (21) | 30 | it has Ingi's yes, in a branch of its own |
| My exception for a database file that is there with a capital letter | 28 | |
| "Setup exists: it runs each step once" | 48 | nothing starts it |
| One action, `db.source`, for both create and set | 40 | |
| Each database is a `[Code]` provider on the actions, as `http` has | 49 | the data source finds it by its kind |
| "A change is always a new step at the end" | 44 | anywhere in the file |
| A setup file for each data source, with `create data source` as its first step (46, 47) | 55 | the step in `Setup` names the goal; that the main one is `/Setup.goal` or `/setup/Setup.goal`, never both, holds |
| `create data source` writes its row at each start (41) | 56 | once, as every step in `Setup` |
| Each database remembers all its setup steps, and the app store's `setup` table, `IsExecuted` and `Record` go (44, 52) | 58 | the table stays for the steps that aren't db steps; `IsTolerableError` and `context.Setup` go |
| "Nothing of that run is saved" for `Setup` too | 59 | only for a data source's setup goal |
| "A setup file whose name has a variable" (43, 50) | 55 | the setup goal of a data source with a variable in its name; the rules hold |
| `return 1` answers a dict, and a dot on a row answers a dict's own `count` | 104 | a `row`, where a dot is a column |
| A `dict` holds its entries through a class of its own, today's way or a row's array (103) | 110 | `dict` isn't changed; `row` inherits it |
| A table refuses a row with a column it doesn't have (run 1) | 108 | it takes the column |
| One counter for the ids of a process (the last part of 116) | 174 | each app that stands on its own has its counter, and a sub app its maker's; chance keeps two of them apart |
| 64 databases open at most (160, as run 7 built it) | 173 | memory decides, and `%!db.setting.open.max%` |
| Stage 1 in eight runs, the build on data sources in 8 (153) | 175 | nine runs, the build in 9 |
| One connection for each data source in a run, on the run's outermost frame, shared by its open answers (88, 90) | 112 | a run has one open answer, which holds its connection |
| A list in `in` is a parameter for each, at most 32,766 | 117 | one value, its json |
| `contains` is written as `like` with the value in the middle | 118 | `instr`, so a `%` in the value is only a `%` |
| Stage 1 in five runs (109) | 111 | seven |
| One open answer in a run for each data source (112) | 163 | one, whichever it's on |
| Stage 1 in seven runs (111) | 153 | eight: data sources in two |
| `set data source` lies on its goal's frame, whatever it stands in (89) | 155 | in a loop or a task, on that item's own |

## Open

The list is at the end of the plan.
