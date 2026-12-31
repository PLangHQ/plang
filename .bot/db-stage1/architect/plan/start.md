# db

A step reads and writes a database, in SQL or in words, and the build says when the SQL is wrong.

**Status, 2026-12-29:** the design is done overall (Ingi). The order: stage 1, events on tables, stage 2, stage 3, and PostgreSQL last. The tests start when Ingi has let test-designer begin. Security has passed it at bce0a0db3 (`../../security/v1/` and `v2/`); decisions 85 to 88 came after, from its findings and from Ingi, and how each finding was answered is in the log. It's worked on `db-stage1`, cut from runtime2 c8e643a0e. Stages 2 to 4 stand here because stage 1 has to carry them; nothing of them is built, and what Ingi still has to say about them is under Open. The decisions are in `../summary.md`. What is marked "the architect's" is not Ingi's word.

**How it's worked:** the heavier way for stage 1, since everything after it stands on its shape: security reads the plan first, and a review comes before stage 2. The other stages the lighter way.

## What the developer sees

```plang
Setup
- create table users, columns: name(text, not null), email(text, unique), created(datetime, default now)
- add column phone to users
- create index on users, email

Start
- insert into users, name=%name%, email=%email%, write to %id%
- select * from users where id=%id%, return 1, write to %user%
- update users, set name=%name% where id=%id%
- delete from users where id=%id%
- get columns in users, write to %columns%
```

And a database for each user. `Setup` says what it is and which goal makes its tables:

```plang
Setup
- create data source users/%user.id%, setup goal UserTables

UserTables
- create table orders, columns: product(text, not null), amount(number), created(datetime, default now)

AddOrder
- set data source users/%user.id%
- begin transaction
- insert into orders, product=%product%, amount=%amount%
- select * from orders, write to %orders%
- select * from products in data source data, write to %products%
- call CheckAdmin

CheckAdmin
- select * from permissions in data source data where user=%user.id%, write to %permissions%
```

`CheckAdmin` is called from `AddOrder`, so it's on `users/5` too, and says so when it wants the main database.

| | |
|---|---|
| `select everything from user where the age is larger than 10` | the builder writes `select * from users where age > 10` |
| `select birthday from users`, and there's no such column | the build stops and names the columns `users` has |
| `write out %user.nmae%` | the build stops: a row of `users` has no `nmae` (stage 2) |
| `%name%` holds `'; drop table users` | it's a name like any other: a value never becomes SQL |
| a row that isn't there, `return 1` | `%user%` is empty |
| a new step in `Setup`, at the end or between others | runs once, at the next start |
| `users` has an `id`, though Setup never says so | every table has one, and plang makes each row's id |
| a step in `Setup` that has run | never runs again, however often the app restarts |
| the first step that writes to `users/5` | the database is made, and `UserTables` runs on it |
| a `select` from `users/9`, which nobody has written to | finds nothing, and makes nothing; `select count(*)` gives 0 |
| a new step in `UserTables`, at the end or between others | runs once on each user's database, when it's next used, by a `select` too |
| `create table` in a goal that is neither `Setup` nor some data source's setup goal | the build stops |
| `%user.id%` is empty, or holds `../7` | the step stops: never a database shared by everybody, or somebody else's |
| `set data source users/%user.id%`, then `call X`, wherever `X` lies | `X` and all it calls are on `users/5`; back in the goal that called `AddOrder`, it's what it was |
| `select * from orders` in a goal nobody set a data source for, and only the users' databases have `orders` | the step stops and names the data source that has it |
| `select * from orders, write to %order%`, then `%order.product%`, `%order[2].product%` | the column in the first row, and in the third |
| `%order!count%`, `!first`, `!last`, `!random`, `!all` | the table's own: how many rows, and so on |
| `%order.count%` | the column called `count`; when there is none, an error that says to write `%order!count%` |
| `select * from settings` in a goal that sets no data source, and both `data` and the users' databases have `settings` | the build warns: which one it reads is up to who calls |

## Stage 1: SQLite

**The actions.** Ingi, 2026-12-28: "it's very well defined which is select, which is update, and so on".

| Action | Answers | |
|---|---|---|
| `db.select` | the rows | Ingi |
| `db.insert` | the new row's id | Ingi |
| `db.update`, `db.delete` | how many rows | Ingi |
| `db.query` | rows, from any other SQL that only reads (`explain`, `pragma table_info`) | Ingi |
| `db.execute` | how many rows, from any other SQL that changes something | Ingi |
| `db.create`, `db.alter`, `db.drop` | nothing | Ingi, 2026-12-28: "create, alter, and drop is the right actions"; again 2026-12-29 |
| `db.upsert` | the row's id | Ingi |
| `db.source` | nothing: `create data source …` | Ingi, 2026-12-29: "db.source it is" |
| `db.set` | nothing: `set data source …` | Ingi, 2026-12-29: "db.set is fine" |
| `db.remove` | nothing: `delete data source …`, which asks the person first (172) | Ingi, 2026-12-30: "remove is fine" |

- `create`, `alter` and `drop` are SQL's own words, and each takes whatever SQL lets it: a table, an index, a view, a column, a foreign key. So there's no action for each thing that can be made, and a new one needs no new action. The rule that only setup changes the structure is then about three actions.
- **An action holds what it says.** SQL that deletes, under `db.select`, is refused, and so is SQL that creates something under `db.execute`. The provider says what a statement does, never a look at its text. SQLite says it itself, before a statement runs (its authorizer; security has tried it). The library plang ships has the calls (`sqlite3_set_authorizer`, `sqlite3_stmt_readonly`, `sqlite3_interrupt`, seen by name in SQLitePCLRaw 2.1.13 and its native library), and nobody has run them from C#. **That is the coder's first task,** before anything stands on it.
- SQLite can't add a foreign key to a table that is there; the table has to be made again and its rows moved. What the llm is told about that is SQLite's provider's to say.
- **The step says what is meant, and the llm writes the SQL** (Ingi, 2026-12-28: "the builder should fix the SQL from the user ... which is not a valid SQL statement, but the intent is there"). It sees the tables and columns, so `user` becomes `users` and `larger than` becomes `>`. It never makes up a column: one that nothing in the table fits stops the build. The build shows the SQL it wrote, so a wrong guess is seen. It's taught and measured, in English and Icelandic, and no code looks for a word in the step.

- **`Sql` holds no variable.** Each `%variable%` is a named parameter beside it, and goes to the database as a value. A variable in `Sql` is refused by the step's check. A list is one value, its json, and SQLite reads it in `in` with a function of its own (117).
- **Each database is one class** under `module/db/code/`. It answers for itself: open, run, which tables and columns, and whether a piece of SQL is right. The actions never ask which database it is.
- **The data source holds its database** (the architect's; Ingi, asked 2026-12-29 whether it shouldn't be a `[Code]` slot on the action: "Yes" to this way). A `[Code]` slot on the action, as `http` and `archive` have, gives the whole app its one default provider (`app.Code.Get<T>()`, `PLang.Generators/Emission/Property/Code/this.cs`), and one app may have both SQL Server and SQLite. So an action goes to its data source and hands itself on, and the data source hands it to its database, which it finds by its kind's name in the same registry at its first use.
- **A select answers a `table`,** the type a csv is when it's read (`type/table/this.cs`), and it's **built first** in stage 1, since `select` stands on it (Ingi, 2026-12-29: "let's do it now. You can decide in which stage").
  - **A dot is always a column, and `!` is always the table's own.** `%order.product%` is the first row's, `%order[2].product%` the third's; `!count`, `!first`, `!last`, `!random` and `!all` are the table's. A name that is no column is an error, also in a table with no rows, since a table knows its columns. For `count` and the others it says to write them with `!`. It never gives the number of rows instead: a column called `count` that is added later would then change what a program does.
  - **It is a kind of list** (the architect's). A list step that is handed a table today makes a list of one out of it, with the whole table as its only row (`type/item/list/this.cs`, `Create`), so `first` would answer the table. As a `list` every list step takes it as it is. A step that answers some of its rows, or the same ones in another order, answers a table. The list class itself isn't changed, and a normal list keeps its dots.
  - The same for a csv: `.count` becomes `!count`; `.rows` goes, since the table is its rows; `.headers` becomes `!column`, the first column alone and `!column.list` all of them, as `%dict!key%` is (item-doors 39). Each column is its name and its type.
  - This replaces "a table navigates by row and then column, never `%t.name%`", which `TableTypeTests` holds. What a table writes in plang's own format stays as it is (kept-values 11, 15).
  - **A row is a type of its own, `row`,** built on `dict` as `table` is on `list` (104; Ingi: "it is different then dict"). A dot on it is always a column, so `%row.count%` is the column `count`, and `!` is the row's own. `if %row% is dict` is false. `return 1` answers a row.
  - **Reading a column that isn't there is an error; setting one makes it** (107, 108, Ingi). `set %row.total% = 5` gives that row a column more. `set %products[0].total% = 5`, or `add` of a row with new names, gives the table one, last, and it's empty in the rows that have no value there.
  - **A table keeps a row as its array of values alone, and makes the `row` when somebody asks for it** (106; Ingi: "so we only get that info lazy style"). The row then holds the table's columns, never the table, which would keep all its rows in memory for one.
- **The rows are read when somebody asks for them, and nothing is worked out before it's asked for** (Ingi, 2026-12-29: "only count the rows if somebody asks for it", "it has to be lazy, like everything"). In SQLite the first of 200,000 rows came in 0.03 ms and all of them in 64 (Python).
  - The step runs the SQL and reads the first row, no more. So SQL that fails, fails in its own step and its `on error` is asked.
  - `%order.product%`, `!first`, `if %order%` and `if %order% is empty` need the first row, and `%order[2]%` three. A table with no rows is empty, whatever columns it has (`equal-and-empty` 38). `foreach` takes one at a time. `!count`, `!last`, `!random` and `!all` read the rest, when they're asked, and count then. Nothing is set on the table beforehand.
  - A row that has been read is kept, so the second read of `%order%` gives the same and asks the database nothing. Two that read at once share the one reading.
  - **The table is as it was when the step ran.** What another connection changes meanwhile isn't seen: SQLite sees to that. What the same connection changes is: 5,000 rows read half-way came out part old and part new, and after a delete only 10 of them came. And a second select on a connection that is half read still sees the old data (security). So **before a db step runs, whatever it is, the answer still open in its run is read to its end** (112).
  - **A connection is held while a step runs and while its answer is open, and no longer** (112). A run has at most one open answer, whichever data source it's on (163), so it never waits for a connection it holds itself (security). When the pool has none left, the open answers of others are read to their end first. Who still waits stops after a time, with an error in plang's words, and never hangs. Before a run waits for somebody's answer (`ask`), the rest is read and the connection goes back.
  - A reading that isn't finished holds its connection, and the database's log grows meanwhile. So it ends with the last row, and what is left at its goal's end is read then, since the variable may live on. At worst that costs what reading everything at once does. What nobody asked for is read for five seconds or 256 MB at most (113, 161), so rows with no end don't hang a program or fill the memory.
  - **What tells it that the goal has ended** (90): an open answer lies on its goal's frame, with `SetItem`, and holds its connection. The frame disposes what lies on it when it ends, which it doesn't today (`call/this.cs`, `DisposeAsync`). That is behaviour inside the locked core with no new member, and Ingi's own way for a transaction ("dispose method should close the transaction if it's open"), used here first. After a cancel it's closed, not read. An error while the rest is read is kept, and is the answer to whoever asks for those rows.
  - **The rows a list holds do the reading** (100). They have a class of their own inside `list` (`Held`, `type/item/list/this.Held.cs`): all that a list does goes through it, so one that is filled as it's asked makes every list step right at once, and `table` stays one class. Asked for a position it reads that far, asked for all of it or for how many it reads the rest, and walked it gives each row as it comes. `list` gets no new member for others, and `is empty` and `if %order%` ask for the first row, never for the count.
  - An error while the rest is read is kept, and thrown as an `AppException` that carries it, since a list's members have no result to answer with. SQLite reads on the thread that asks. A database over the network would hold that thread meanwhile, which stage 4 has to answer.
- **The types:** a column's declared type says what plang type its value is (a `datetime` column gives a datetime, not a text).
- **The `.pr` says which table and columns a step touches,** and how: reads, updates, inserts, deletes (Ingi, 2026-12-29). The database says it when the build checks the SQL, never the llm. Run in Python: SQLite's authorizer names them through a join, a view and a cascade too, and a column in the `where` counts as read. An insert's columns are the ones the step names, since SQLite names only the table there. A join with `using (…)` or `natural` is refused by the build, which says to write `on`: SQLite doesn't say what such a join reads (162).
  - A step that reads every column of a table says just that, and names none (Ingi: "If there's a star … It's just every column").
  - It's what the build found, not something the llm fills in or is asked for. It lies in the `Sql` property's own `properties` (141): `"properties": {"table": {"users": {"read": ["name", "phone"]}}}`. The words are `read`, `insert`, `update` and `delete`, each a list of columns; `["*"]` is every column, an empty list none (`count(*)`).
- **The file:** no step can read `.data` as a file. Opened as plang's own store is (`store/sqlite/this.cs`): through the gate, a pool of its own, the folder its owner's alone. A user is deleted by deleting one folder. While the program runs, the next write notices that the file is gone, or that another was put there, and goes on as after a restart (169); a read may answer the old rows until then. What two apps on one folder share is settled with the web server.
- **In a test** it's in memory and empty, and the app's Setup has run on it. A test never touches the real file.

**The id** (Ingi, 2026-12-28: "when you define a table in the setup, you never really need to define the ID column. ID column is always there"):

- Every table made in setup has `id`, a whole number and its primary key, also when the table has a key of its own (which is then unique). The llm sees the column, and no step has to name it.
- **plang makes the id, before the insert:** a snowflake: the time, and a number that starts by chance in each new millisecond and counts up from there (176). So rows in two databases don't have the same id, and they can be put together. Two programs that each make a row in the same millisecond have the same one about once in two million; in one database that stops the insert, or the upsert (177), and nothing is overwritten. The history of every change will stand on it later; the history itself waits.
- Each row of a list, and each row of an `insert … select`, gets its own: in the second the SQL asks for it with `snowflake()`, a function the provider gives SQLite (133). `upsert` on a row that is there keeps that row's id and answers it (132).
- `insert into users, id=%id%, …` keeps the id the step gives.
- In somebody else's database a table has the key it has.
- An id has 19 digits, and a browser's JavaScript rounds a number that long. How it's written to a page is settled with the web server.

**Data sources** (Ingi, 2026-12-28: "it needs to be able to find that data source"):

- **`Setup.goal` is the data source `data`, with nothing said, and `data` is the default** (Ingi, 2026-12-28). A simple app never names one. It lies at `/Setup.goal` or `/setup/Setup.goal` (Ingi, 2026-12-29); when both are there the build stops (the architect's).
- **`create data source` says what a data source is, `set data source` picks one** (Ingi, 2026-12-29: "Setting the data source. Creating is another thing"). What it is: its name as written, its path when one is given, its kind and its setup goal. It moves no step to the new database: the rest of `Setup` stays on `data`. The kind is said there and nowhere else (`create data source shop, sqlserver`), and SQLite is the default, as in v0.1 (the architect's, told to Ingi).
- **The app's data sources are kept in the system database,** the app's own store (`.data/setting/data.sqlite`), a row for each (Ingi, 2026-12-29: "We need to have a list of data sources somewhere stored in systemdb"). A row is the data source itself, written by its own tags. `create data source` writes it, once, as every step in `Setup` runs once. A changed step is a new one, so it runs and its row takes the old one's place.
- **Which one a step uses:** the one it names; else the one set nearest to it on the call stack; else `data`. The build refuses a name the step doesn't say (188), since a write to another database would say nothing. In v0.1 a step that named none got whichever the builder had decided, which its own docs warn about.
- **`set data source …` holds for the rest of its goal and for every goal it calls, in whatever file, and all they call. When its goal ends, its caller is back on what it had** (Ingi, 2026-12-29: "It's all about the call stack of the execution"). It lies on its goal's frame, and a step looks outward through the frames.
  - **In a loop it holds for that item's turn,** and after the loop the goal is on what it had (155). An item of a loop, and a call in parallel, has a frame of its own, and it lies there: otherwise two items side by side would share it, and one user's rows would go into the other's database.
  - As a step of `Setup` it's refused (158): `Setup` is on `data`, and a step there that wants another database names it.
  - The name gets its value when `set` runs. `%customer.id%` changed afterwards moves nothing to another customer's database (security).
  - A goal called in parallel keeps what held when it was called, also when its caller sets another one meanwhile (security). Its first frame's caller is the caller's frame (`module/goal/call.cs`), which a later `set` writes on. So **a goal's frame keeps each `set` with the step it was said in**, and a step that looks outward takes, in each goal's frame, the last one said before the step it comes through (89). A later `set` belongs to a later step, so the parallel goal never sees it.
  - The caller is back on its own however the goal ended: an error the caller handles, a cancel, a time limit.
  - A goal that an event runs is on the call stack of the step it ran for, so it has that step's data source. One that writes a log in the main database says so, and the docs show it.
  - A goal that waits for an answer and goes on later has the data source it had. What lies on a frame with `SetItem` isn't kept in a snapshot (`call/this.cs`, `_items`), but the frame's own `property` is (tagged `Snapshot` there), so the names lie in it (89). A program can write in `property` too, so what is read from it goes through the same check as a name a step says itself.
  - A goal called on another actor is on `data` in stage 1, never on a guess (69, security). That call is a chain of its own (`actor/context/this.cs:47`), and nothing in it leads back to the caller. Giving it its caller's needs a change in the locked core, which is Ingi's.
  - **A sub app never has its maker's.** It has data sources of its own, and begins on its own `data` (security; the architect).
- **What the build can know about it** (the architect's, until the builder knows who calls a goal: Ingi asked for a branch for that, 2026-12-29, and it replaces this). A goal's file doesn't say who calls it, and a caller can change without it. So each goal is judged by what it says itself:
  - It names or sets a data source: its SQL is checked against that one.
  - It says none: its SQL has to fit one of the app's data sources, any of them. When it fits none the build stops.
  - **It says none, and its table is in more than one: the build warns and names them.** Otherwise a check of `permissions`, meant for the main database, would quietly read a table the user can write in (security). `in data source …` in the step ends the warning. It isn't a stop, since a goal meant for two data sources (row 16d) couldn't be built then.
  - The saved SQL of a goal that isn't built again is checked too, on every build, since a table may have come or gone in `Setup` meanwhile. The build checks saved steps already (`goal.Reopen`), so it's the action's own check that has to ask.
  - At run a table the data source doesn't have stops the step, and the error names the one that has it. It's never looked for in another.
- **Where it lies** (Ingi): its name is its folder under `.data/.db/`, so `users/%user.id%` is `.data/.db/users/5/`. A path can be given instead, and goes through the permission gate as any path does: `create data source archive, path /archive/old.sqlite`. One path is one database, so a name with a variable takes none (178, from security).
- **Every `create data source` is in `Setup`, and names the goal that makes its tables** (Ingi, 2026-12-29: "we can define the goal that creates all the tables and columns and such"). One anywhere else stops the build, which says to move it.
  - The goal has any name and lies anywhere (Ingi: "we can call the other goals whatever we like"). Its name is written in the step, never in a variable, so the build can run it. One that isn't there stops the build.
  - A data source without one has its tables already: somebody else's database. The build doesn't know its tables, so it checks what can be known and warns that the rest wasn't checked (180). plang never makes its file, so when it isn't there a step on it stops, whether it reads or writes (159).
  - Being named there is what makes it a setup goal, so the folder `/setup/` says nothing any more, apart from `/setup/Setup.goal` (`goal.IsSetup` asks for the folder today). `create`, `alter` and `drop` run only as `Setup`'s own steps, and as a setup goal's own steps while it sets up its database, so an ordinary `call UserTables` stops at its first `create table` (the architect's). A goal that an event runs meanwhile can't do it either. Both the action and SQLite's authorizer refuse it, never a mark on the frame alone (security).
  - One goal can be the setup goal of two data sources. The build checks it on both.
- Its name can hold variables: `users/%user.id%`. A step finds it by the parts that are written: `users/%id%` and `users/5` in a step are the `users/%user.id%` of `Setup`, and `users/5/x` is not. A variable is a part of its own between slashes, never `user-%id%` (154), and what a step has in its place is a value, also when it's written out: `users/aB` is aB's. Two data sources whose names have the same written parts stop the build, and so does `create data source users/5` beside `users/%user.id%`: they'd be two with one file (security).
- **`delete data source users/%user.id%` deletes one database, and asks first** (`db.remove`, 172; Ingi, 2026-12-30: "Raise ask user that he needs to answer"). The person who runs the program is asked `Delete the database users/5 and everything in it? It can't be brought back. (y/n)`.
  - It's asked through `actor.Permission.Ask`, as the build asks before it makes a new app. A variable a step sets (`%!ask.answer%`) or an event on `ask` can't answer it. `n`, no answer, or nobody there to ask stops the step with `PermissionDenied`, and nothing is deleted. So a job that runs at night with nobody there deletes no database, unless the developer has said who answers for the program with `set input channel as Answer`: that goal is then the program's input for every question, and that's written out in the code. A plang test answers in the same way.
  - What is deleted is what was asked about: the values in the name are taken before the question. A database that isn't there stops the step with `DatabaseMissing`, and nobody is asked.
  - The data source stays in the app's list, so the next write for that user makes a new, empty database.
  - Only one that has a setup goal, which plang can make again. `data` is refused, and so is a file somebody else made: that one is `delete file`'s. No step of `Setup` or of a setup goal deletes one.
  - Its own files go, and its folder only when it's empty then: `users/%user.id%/mail` is a data source of its own, in a folder inside, and is deleted by a step that names it.
  - Steps that are on it are waited for, as long as for any busy database, and then it stops with `DatabaseBusy`. Nobody can come to it while it's being deleted.
  - A build deletes nothing and asks nobody. How the question is put over the web, where the goal stops and goes on when the answer comes, is settled with the web server: `Permission.Ask` doesn't read an answer that comes back that way.
- **A path that is given may not lie in `.data`:** a user's database is reached by its name alone, and plang's own stores never (security). A build makes no file there, or anywhere else.
- A row whose kind isn't loaded stops the step. The kind is looked up by its name and never loads anything (security).
- **A variable in the name is one name** (security, 2026-12-28; otherwise two users end up in one database):
  - It's a text, a whole number or a guid. Empty, a secret, a yes/no, a date, a list or a dict stops the step. A secret would give every user the folder `****`.
  - `aB` and `Ab` are two users, also where the file system says they're one. A small letter, a digit, `_` and `-` stand as they are in the folder's name, and anything else is written as `~` and its code. So `5` is still `users/5`, and a `/` or a `..` reaches nothing.
  - **The name is always lower case** (Ingi, 2026-12-28: "force lowercase on the plang level"): `Users/%user.id%` is `users/…`, and a path that is given is made lower case too. "If somebody wants to bring their own database … he would just have to rename it" (Ingi, 2026-12-28). A database that is there under a name with a capital letter, where the lower-case one isn't, stops the step, and the error says to rename it: otherwise an empty one would be made beside it with nothing said.
  - A capital letter in a variable's value (an id from another system) is written as a code in small letters, so the name is lower case and `aB` and `Ab` stay two users (the architect, for security; told to Ingi).
  - This is SQLite's, whose database is a file. Another database is a provider of its own and names things as it likes (Ingi, 2026-12-28: "that's a different code provider, so he can do what he likes").
  - It has at most 64 characters, and a longer one stops the step. A name Windows keeps for a device (`con`, `nul`, `com1` and so on) is written in the code form (security).
  - `main` and `temp` are SQLite's own words, so no data source has them.
  - A link in place of a user's folder is refused. The file is opened through the gate, and looked at again right before SQLite opens it, as plang's store does.
- **A live database is always a file on disk. Reading makes none; the first write does** (Ingi, 2026-12-29: "let's go with the one in memory"). A `select` from one that isn't there runs on an empty one in memory, made for that `select` by the setup goal's steps and thrown away after, so it finds only what the setup goal itself puts in. An empty list would be wrong for `count(*)`, `sum` and `exists`, which always give a row. Making the file would leave one for every visitor who only looks. It costs some 0.3 ms with 10 tables and 5 indexes, against 4 ms and 64 KB for a file (measured in Python on planghost, not through plang). Each read looks for the file anew, so the first write is seen by the next read; and the one in memory is that read's own, never shared by two names (security): a setup step can put the user's id in a row. A read opens a file that is there without leave to make one, so it never leaves an empty file (security). A program that writes for whatever id it's sent still makes one for each: that check is the program's, and the guide's first lines say to write only for an id you have checked.
- A database is opened by the first step that needs it. Thousands of users mean thousands of files, and memory decides how many are open (173). Up to 64, nothing is asked. After that, each time one more is to be opened, plang asks how much of the server's memory is in use, by every program on it: while a fifth or more is free it's opened and none is closed, else the one used longest ago that nobody is using is closed for it (160). No timer, and nobody else waits while one is closed. `%!db.setting.open.max%` gives the most that may be open; not set, memory alone decides. A step on a database that is open pays nothing for any of it.
- Which kind of database it is and its connection belong to the data source, so one app can have its main one in SQL Server and its users' in SQLite.

**Setup is written, and nothing starts it.** `goal/setup/this.cs` has the class, and only tests call its `Start`, `IsExecuted`, `Record` and `IsTolerableError`. Run on c8e643a0e: an app with a built `Setup.goal` and `Start.goal` runs `Start` alone, and `plang Setup` is refused. So it's built here:

- **Each step in `Setup` runs once in the whole life of the app, however often it restarts** (Ingi, 2026-12-29: "one execution in the lifetime of the application itself"). That holds for every kind of step, such as one that writes the first config file. What should run at every start belongs in `Start`. A db step and the mark that it ran are saved together. Any other step can run twice, if the machine dies between the two or two processes start on one folder at once, and it runs again when `.data/setting` is deleted (security; told to Ingi). The docs say so.
- **The app's start runs `Setup` before its goal** (`Launch` in `app/this.cs`), the steps that haven't run. A build doesn't, and neither does a sub app on its maker's folder, whose maker has (the architect's).
- **A data source's setup goal runs when the database is first written to,** the same way whether its name has a variable or not (Ingi, 2026-12-29: "maybe it should be created on first use"). The first write makes the database and runs it all. When the database is there, whatever in the goal hasn't run on it runs first, before a `select` too, which would otherwise stop on a missing column.
- **Each setup step is known by the hash of its text, and it's kept that it ran, and when** (Ingi, 2026-12-29: "we should know each setup step, what has run"). Where it stands in the file doesn't matter, so a step can be added between others (Ingi: "which has been a problem before"). Where others have run it runs after them; on a new database, in its place. v0.1 kept one hash for a user's whole file and ran all of it again, so an `insert` in it gave a second row.
- **It's kept where the step did its work** (the architect's): a db step in the database it changed, saved together with the change or not at all; any other step, such as a config file or `create data source`, in the system database. So a database that is deleted gets its tables again, and a database two machines share gets its tables once, while each machine gets its own config file.
- **A step whose text is changed is a new step, and runs.** Two steps with the same text are told apart by which of them it is: a column added, dropped and added again is three steps (told to Ingi).
- **When a step fails** (the architect's): in `Setup` the start stops there, what ran before it stays, since a written file can't be undone, and the next start goes on from the failed one. In a data source's setup goal nothing of that run is saved: all of it is one transaction (156).
- **A data source's setup goal holds only db steps, all on its own database, and reads only the variables in its data source's name** (the architect's; with a variable in the name or without, since both run at the first write). It runs in the middle of whatever step first uses the database, so it can't hang on what that step's goal has set.
  - A step in it that isn't a db step, one that names another data source, and `set data source` stop the build. Such steps belong in `Setup`.
  - A variable is its whole path: beside `users/%user.id%`, `%user.role%` stops the build (security).
  - They get their value from the name that is used, as text (157): with `set data source users/%customer.id%`, the `%user.id%` in `UserTables` is the customer's, never the one who is signed in. The same with `users/5` written out.
- **The run that sets up a database lies on the call stack.** A step under it on the same database takes part in that run and never starts it again: the setup goal's own `insert`, and one in a goal that an event runs (security). A step anywhere else waits until the run has ended.
- These go: `IsTolerableError`, and `context.Setup`, which nothing in production reads. The app store's `setup` table stays, for the steps that aren't db steps. Neither is in the surface golden.
- A table is made and changed only in setup. Elsewhere the build refuses it, as v0.1 does.
- **A table or a column that is there already is a warning, never an error** (Ingi, 2026-12-28: "it should just note that it's a warning, basically"). The step counts as run, and Setup goes on. When the table that is there lacks a column the step names, the warning names that column, since nothing else would tell. The provider answers whether it's there, never the error's text; SQLite gives no error code of its own for it, so its provider looks at the tables it has. The warning is a line on the running actor's `error` channel, where plang already says such things in a run (`call/action/this.cs:82`), never the `warning` type, which is the build's (91).
- v0.1's warning when a step that has been built is changed or removed comes along. A moved one is no change.

**The build's check:**

- **The provider checks its own SQL** (Ingi, 2026-12-28: "Each database needs to know how to validate the SQL statement"). The build only asks it. What follows is SQLite's way.
- **The build makes the data sources itself, in memory, as v0.1's does** (Ingi, 2026-12-29: "it will run the create of those tables, and that's all SQLite in memory"). `Setup` is built first, then the goals its data sources name. `create data source` gives a database in memory, and each create, alter and drop is run on it as it's built, so the tables are checked and every later step's SQL is checked against them. That is the build's list; it doesn't read or write the app's.
- A setup goal that hasn't changed isn't built again, so its saved SQL is run in memory when a step first needs it. Only its `create`, `alter` and `drop` steps are run there, never another step of `Setup` (144). A step of `Setup` is checked on the steps before it, and an answer that was refused leaves nothing behind.
- A goal belongs to the nearest `Setup` up from its own folder (143), since one build goes through small apps that lie in folders of their own, as those in `test/` do.
- A saved step is judged when its goal's turn comes, after `Setup` is built (145).
- Each step's SQL is prepared there, not run. What the database says goes back to the llm with the columns of the tables it named, and it answers again.
- **Better than answering again is knowing first:** the writer is shown the app's tables and columns when a db action is listed for the goal, as it's shown the app's `*.schema.json` files today (`BuildGoal/Properties.goal`).
- A Setup that isn't built yet is said as that, not as bad SQL.

**What v0.1 has that was missing here** (read 2026-12-28: its docs, its code and what was fixed in it):

- `insert or update` (upsert): an action of its own, `db.upsert` (Ingi: "Insert or update is its own action. I agree with that"). It answers the row's id.
- **A whole list or a form at once, and the step says what goes in which column** (Ingi, 2026-12-28: "it needs to define what columns it should write to. It also needs to ... be able to map"):
  - `insert %form% into users, name=fullName, email=netfang`: the column to the left, the field of the row to the right. `only name, email` when the names are the same.
  - A column can also get a value that isn't in the row: `insert %products% into products, name=title, price, store=%store.id%`.
  - In the action the list or the form is `Row`, `Field` says which field each `@name` takes its value from, and `Value` holds what is the same for every row (131). A list answers its rows' ids in their order, a form one id.
  - A step that names no column stops, and the build warns, as `call` does without `allow`. A field the step doesn't name is left out: a `role` that somebody adds to a form goes nowhere.
  - The build checks the columns, since they're in the step. A field that isn't in the row is empty where the column may be empty, and where it may not, the step stops and names the field.
  - All the rows are saved or none. `update users with %form% where id=%id%, name=fullName` says it the same way.
- **No row was changed:** `update` stops with `NoRowsAffected`, unless the step says that's fine; `delete` doesn't (Ingi, 2026-12-28). In v0.1 both did.
- `return 1` with one column gives the value itself: `select count(*) from users, return 1, write to %count%` is a number.
- A list or a dict is one value, its json, everywhere (117). In `where id in %ids%` SQLite reads the list with `json_each`, so an empty one finds nothing and there's no limit on how long it is. Another database does it its own way.
- `like '%apple%'` looks like a variable, and programmers will write it. v0.1 found nothing and said nothing. **The build stops there** and says what to write: `like '\%apple\%'` or `contains apple` for the word, `contains %apple%` for the variable (164). The words (`where name contains apple`) are the way to say it, and the llm writes `instr(lower(name), lower(@part)) > 0`. `starts with`, `ends with` and the three with `does not` are said and written the same way, and mean what they do in `if` (166). Upper and lower case are SQLite's own: the same for a to z, and two letters in every other alphabet and for letters such as `é` (167). What is looked for is always a parameter, so the SQL never holds a `%apple%`, and a `%` in the value is only a `%`. In a `.sql` file a `%` is only a `%`. `\%` is a plain `%` in all of plang since `equal-and-empty` (Ingi's yes, 2026-12-28), and the words stay the usual way.
- **SQLite checks foreign keys only when told to,** for each connection. Always on; off only while a `drop` runs (134), since it would otherwise delete the rows of other tables that point to the one that goes. So a setup can make a table again: make the new one, move the rows, drop the old, rename the new.
- **One writer at a time:** the others wait without holding a thread. v0.1 once had 45 of 64 threads asleep here at 100 requests a second.
- Two steps that use a new user's database at the same moment: one makes it, the other waits.
- **A setup step that fails is loud** (Ingi: "they should fail out loud"), apart from what is there already. In v0.1 a failed change to a user's database went unseen for nine months.
- The build warns when the step names a column the SQL doesn't use: the llm dropped it.

**Fast** (Ingi, 2026-12-29: "Make sure coder thinks about speed, overhead, memory. Fast fast fast"). The rule is Ingi's, the ways are the architect's:

- **A statement is prepared once on a connection and kept,** by its SQL and its action's list. Prepared each time, as run 1 does it, an insert took 5.9 µs and a select of one row 8.9; kept, 2.0 and 2.2 (Python on planghost, the machine busy; not through plang or C#).
  - The same SQL under another action's list is another statement, so what security asked for (64) holds.
  - When it has run it's reset and its parameters are cleared, so it keeps no value and no old view of the database. A connection keeps a set number of them, and the one used longest ago goes first.
  - One is never handed out while its rows are being read, since those are read to their end first (112).
- **The rows of an answer share their columns' names and positions.** A row's own is its values, in one array (103, 106), and nothing else is stored for it. The table is born through its type's `Create`, once, and its rows are what is in it, as the dicts in a json document are.
- **A value is made once** on its way from SQLite to the variable: no list of cells first and rows after, as the csv reader has it.
- **What a program writes out is written row by row,** never gathered first.
- **It's measured, beside SQLite alone.** `Tools/Bench/run.sh` gets a part `db`: an insert, a select of one row by its id, 10,000 inserts in a loop, and 100,000 rows, the first of them and all; time and bytes, and what the rows weigh once read. Each stands beside the same work done by SQLite without plang in the same process, so the number that's followed is what plang adds. The first row is recorded in run 2, and from then on the codeanalyzer compares at every review.
- **SQLite doesn't wait for the disk at each save** (122, Ingi). A power cut can lose the last saves, and never damages the database. `- set %!db.setting.synchronous% = full` waits every time, for a program that can't lose a row; the docs say when to use it. All of them are under `%!db.setting%`, and each implementation knows how to get what it needs from there (Ingi).
- Speed never takes away a check: the list, the gate and the rows read only when they're asked for stay.

**What SQL can do on its own** (security, 2026-12-28; it tried SQLite's authorizer, which says before a statement runs what it's about to do):

- `attach`, `detach`, `vacuum into` and a loaded extension open files by themselves and would go round plang's permission gate. **A short list says what each action may do, and everything else is refused.** `query` may select, and read the pragmas that describe a table. A pragma that sets something is refused. That a statement only reads isn't enough to ask: SQLite says so of `attach` too.
- **The list belongs to the statement, not to the connection** (security, 2026-12-29). A connection from the pool still has the list of whoever used it last, so an action's own is set before every prepare, and one that refuses everything when the connection goes back. The authorizer is asked when a statement is prepared, and again while it runs (`vacuum into`, a pragma read as a table, tables that have changed; found by the coder in run 1). So a statement's own list is in force both times, and before every read of an open answer. A prepared one is never used again under another action's list.
- C# has to keep the authorizer's callback alive for as long as the connection is open, or the process dies when it's collected.
- Every connection the provider opens, in memory too: no extensions, `defensive` on, `trusted_schema` off, no attached databases (stage 3 raises that for its own), and limits on the length of a value and of the SQL.
- `query` and `execute` never make anything: no table, temporary or virtual, no view and no trigger.
- One statement at a time. `select 1; attach …` is refused.
- The same holds in the build's own database in memory, where a downloaded app's Setup would otherwise write files as whoever builds it, and in a file somebody gave us, whose triggers and views run when it's used (SQLite's own settings for that: defensive, `trusted_schema` off).
- Which setup steps have run is kept in the database, and no statement of a program may touch it: refused by the name SQLite has worked out, so through a view, a trigger, quotes or `main.` too. Whoever makes a file can write in it which steps have run, so an app that takes in a database from a user can't trust that. The docs say so.
- An id says when it was made and can be guessed, so it's never a secret, and an `insert` or `upsert` with an id from a request can land on somebody else's row. The docs say so.
- When the provider connects several databases for a transaction, it does so itself, by paths that have been through the gate.
- **A sent field's name is never put into SQL.** It's looked for among the table's columns, and one that isn't there stops the step.
- A step's time limit and a cancel stop a statement that is running. A cancelled token alone doesn't: SQLite has to be told. By its documentation `sqlite3_interrupt` stops everything that is running on the connection, so also a select that is half read, while its progress handler stops only the statement that is running then. So it's the progress handler, unless the coder finds it otherwise (nobody has run it).
- **A database's error is plang's own,** by the database's code for it (a value that is there already, one that is missing), since some databases put the row's values in their text. The database's own words go to debug.
- A value that goes into a database leaves the program, so it asks `View.Send` as any other does (`Documentation/v0.2/sensitive.md`). It comes back as plain text; a column of the type secret comes later.

**Stage 1 is built in eleven runs** (92, 101, 109, 111, 153, 175, 182, 192), each reviewed before the next one stands on it:

1. The `table` type, and SQLite opened with its list of what a statement may do. Done 2026-12-29 (029762a96).
2. SQLite gives rows, fast: values in and out, statements that are kept, rows read when they're asked for, and the bench. No action yet, all of it in C#. Done 2026-12-30 (1255de5a5).
3. `row`, a type of its own, stored as its values alone. Done 2026-12-30 (a75c28436).
4. A program with a database of its own: `Setup`, `create`, `insert` of one row and `select`, on `data`. Done 2026-12-30 (316740750).
5. The other actions, and a whole list or a form at once. Done 2026-12-30 (9b277ef6f).
6. The build: the writer is shown the tables, the SQL is checked, and the `.pr` says which tables and columns a step touches. Done 2026-12-30 (05887d55b).
7. Data sources in a running program. Done 2026-12-30 (1e0bf3532).
8. Row ids, how many databases are open, and `delete data source`. Done 2026-12-30 (810b25ad1; its last production code is 329460e34).
9. The build knows the data sources: its checks and warnings, all in C#. Done 2026-12-30 (ef35572cb; its last production code is 9eab2335b).
10. The words: what the llm is taught of data sources, `starts with` and the like, and the plang tests. Done 2026-12-31 (01eb36896; its last production code is b95ff7bc4).
11. runtime2 merged in, a data source the step doesn't say refused at build, the auditor and the page for developers (`doc/databases.md`). Done 2026-12-31 (2f671ec32; its last production code is 058e502de).
12. Three small things before the merge, and a step that asks for a transaction stops the build. Done 2026-12-31 (cf71f75ab; its last production code is ad015e068). Stage 1 is done.

## Events on tables, built right after stage 1

```plang
Start
- after phone in users is updated, call PhoneChanged user=%!data%
- after insert into orders, call SendReceipt order=%!data%
- before delete from users, call CheckDelete
- after select from salaries, call LogAccess

PhoneChanged
- send email to %user.email%, "Hi %user.name%, your number was %user!old.phone% and is now %user.phone%"
```

- **An event is bound to a table or to a column in it:** updated, inserted, deleted, selected (Ingi, 2026-12-29). The module declares them, as `window` does its own (`[Events(…)]`), so no moment is added to the core.
- **A column is updated when its value changes** (Ingi: "only when it's updated"). A form that saves the same phone again starts nothing. An `after` goes by the values and never by the columns the step names, so a computed column that is `stored`, and one a file's own trigger changes, start theirs too. A `before` can only go by what the step names, so one on a computed column is refused.
- **The goal runs once for a step, with a table of the rows that changed,** whole rows (Ingi: "we should just send a list of all that is updated"). One row is a table of one, so `%user.name%` works as it is. When nothing changed, it doesn't run.
- **`!old` is the row as it was** (Ingi), on the table and on each of its rows. After an insert it's empty.
- **After a delete `%!data%` is the rows that were deleted** (207; Ingi, 2026-12-31: "Yes"), so `%!data.name%` is the name it had, and `%!data!old.name%` the same. The goal gets the rows the step touched, whether they were inserted, updated or deleted.
- **How the change is known, with no select first:** the provider's. SQLite calls plang for each row it is about to insert, change or delete, with the row's old and new values (`sqlite3_preupdate_hook`), and plang keeps the ones an event listens to (201). It's one step: nobody changes the row in between, and the rows aren't looked for twice. Nothing is made in the database, not even for the connection.
  - It's set around one statement, as `sqlite3_update_hook` is today (`connection/handle/this.cs`, `Start`), and only when an event listens to a table the statement writes in. With none, a statement costs what it does today.
  - SQLite tells of a row that is written with the value it had, so plang compares the column itself.
  - The library plang ships has it on Linux, Mac and Windows (read in the files, 2.1.13); the .NET wrapper doesn't show it, so plang calls it by a `DllImport` of its own.
  - What it tells of is shown by a test against that library (`PreupdateTests`, c383938e9): rows that go or change with others, rows `insert or replace` takes away, tables `without rowid`, and which rows of a statement that failed were kept. Being told costs some 0.03 µs a row, and reading and keeping a row of five columns some 1 µs and 504 bytes.
  - **The row an event is handed is the row a select gives:** a date is a date and a `bool` a `bool`, by the same reading of a column. A whole number in a `real` column comes from the hook as a whole number, and is a decimal as in a select.
  - **`delete from users` with no `where`** tells of nothing when it was prepared with no hook set. So a statement that was, is prepared anew the first time an event listens to what it writes.
  - **A computed column that isn't `stored` isn't in the row** (205), since SQLite doesn't give it. A step that reads it from the event's row stops, and the error says that it's worked out when it's read, and to write `stored` in Setup. An event on such a column is refused, at build too: nobody could tell whether it changed.
  - **What is saved starts the event, also when the step then fails** (206). `insert or fail` keeps the rows before the one that failed: their event runs, and then the step's error goes up.
- **A database that can't give the old values still starts the event, without them** (Ingi, 2026-12-29: "we would just send the event, without that information"). `!old` is then empty, and after a delete so is `%!data%`. It can't tell either whether the value changed, so the event on a column runs each time a step writes to it, and that's fine (Ingi: "Doesn't really matter"). No warning; the docs for that database say so.
- **Nothing of it can be reached by a program:** the rows are plang's own, in memory, and there is no table or trigger of plang's to name. A program's list refuses everything in `temp`, as today. A file somebody else made may have triggers and views of its own, as old databases do, and it isn't refused for that (security would refuse it). What they do is held to the same list, inside that file; the rows they change start events as any others; and the docs say they run.
- **The pool:** which events listen is asked at each statement, so one bound later is heard on every connection, and nothing stays on a connection that goes back.
- **What the kept rows may take:** a table keeps every row it's handed, so an update of a million rows with an event on it holds a million rows. The same room as for rows nobody has asked for (`Room`, 256 MB): past it the step stops, says so, and nothing of it is saved.
- A `before` event is handed the step's options, as before any action (`Documentation/v0.2/events.md`): which rows it would touch isn't known yet.
- **What a `before` event guards is every way the app has to do it** (security). Which tables a statement touches is asked of the database, never of the step's words, so the event on `orders` runs before a delete from `users` that takes orders with it.
  - `insert or replace` deletes the row that is in its way, and SQLite doesn't name that beforehand. The hook is told of it (in SQLite's own source, `delete.c`). So when a row goes from a table whose `before delete` event hasn't run for this step, or that has a `before update` on it or on a column (211: a replace rewrites the row and is no update), nothing of the step is saved: a commit hook says no, and in a transaction the step's own part is undone. The error says to write `insert or update`.
  - Another program that opens the same file starts no events, and isn't stopped by one. What has to hold there too is a constraint in Setup. The docs say so.
- **What counts as selected** (204): a statement with a select in it that reads the table, whichever action runs it. So `insert into archive select … from salaries` starts the event, and an update that only looks at `amount` in its `where` doesn't. The database says which it is as the statement is prepared.
- A selected column is matched with what the database says as the statement is prepared, never with the `.pr`, so SQL that isn't in one (stage 2) is matched the same way. A step that reads every column matches them all.
- Rows that go with another (`on delete cascade`) are deleted as any others, and their event runs (the architect's).
- An event doesn't run inside its own run, as today, so a goal that updates `phone` in `PhoneChanged` doesn't go round for ever.
- An event says its data source as a step does. With none said it's for every data source that has the table (the architect's): it runs for the one the step changed, with that one's rows, and never for another. A sensitive column in the rows stays `****` when it's shown.
- A setup goal's own steps start no table events (the architect's): they run in the middle of somebody else's step.

- **In a transaction the goal runs after it has ended and is saved** (Ingi, 2026-12-29: "it should be after the transaction end"). What is undone starts nothing. The rest here is the architect's:
  - The goals run in the order of the steps, once for each step, each with the rows as that step left them. What waits is kept with the transaction, by the part of it the step is in, so a part that is undone takes its rows with it.
  - A transaction that joined another's waits for the outer one.
  - A goal that fails then can't undo what is saved. Its error goes up as any `after` event's does, from the end of the transaction.
  - It has the data source it would have had right after the step.
  - A `before` event runs at once, inside the transaction, and can stop it. So does an event on a select, since a read isn't saved or undone.
  - With no transaction the goal runs right after its step.
- **The path** (the architect's): `%!db.table["users"].on.insert%`, `%!db.table["users"].column["phone"].on.update%`, and `%!db.source["shop"].table["users"]…` for one data source. `Build` in `on.event` walks it, so a table or a column that isn't there is said at build.

  - **How the path is reached** (202; Ingi, 2026-12-31: yes). A module shows its actions and its settings, and nothing else (`module/this.cs`, `Get`), so `%!db.table%` finds nothing today. So a name after a module is looked for among the module's own nodes first, by the class at that address (`app.module.db.table.list`), as its settings are found by `app.module.db.setting`, and then among its actions. It's in `Get`, in the locked core. Nothing else in the events needs the core.
  - **`%!db.source%` is the data sources** (208; Ingi, 2026-12-31: "A"), and `%!db.source["shop"]%` one of them. `db.source` is an action too, the only name in any module that is both, and the action is `%!db["source"]%`, by the brackets a module has today. An event on it is `%!db["source"].on.start%`; without the brackets the build refuses it, since the data sources have no such moment.
- **A table in a database is `db.table`, and a column in it `db.column`** (203), as a data source is `db.source` today. No step names one as a type (`Internal`), so `table` goes on being the rows a select answers.
  - It is a name, and the data source when one is said; with none said it `Has` the table by that name of every data source.
  - The one a statement touches is known by its data source as Setup writes it (`users/%user.id%`), never by the values: an actor keeps a list of events for each thing it was asked about, for as long as it lives, and with the values that would be a list for each user.

**Its tests** (plang in words, unless it says C#):

| # | What | Expected |
|---|---|---|
| E1 | an event on `phone`; a form saved with the same phone; with a new one; with an empty one | nothing; the goal runs once; once |
| E2 | the same, on an update that changes three rows and leaves two as they were | once, with a table of the three |
| E3 | `%user.name%`, `%user.phone%` and `%user!old.phone%` in the goal; in a `foreach` over the rows | the row as it is, and as it was; each row's own |
| E4 | an insert of three; a delete; a delete that takes other rows with it | `!old` is empty; the deleted row, by its columns and by `!old`; the other table's event runs too |
| E5 | an event on a select from `salaries`; on the column `amount`, with `select *`, with `select name`, and with `amount` only in the `where` | runs; runs, doesn't, runs |
| E6 | a transaction with an insert and then an error; the same that goes well | the goal never runs; runs after the save, and reads the row in the database |
| E7 | two inserts and an update in one transaction, an event on each | three runs, in the order of the steps |
| E8 | a goal in the transaction whose own part is undone, and the rest saved | nothing for what was undone, the rest runs |
| E9 | a `before` event on delete that throws, inside a transaction and outside | the row is there |
| E10 | the event's goal fails after the save | the error comes up, and the row is there |
| E11 | the event's goal updates the same column | no round after round |
| E12 | an event with no data source, and one on `shop` only; the table in both | runs for both; for `shop` |
| E13 | C#: with no event listening, and after the event is taken off | no hook is set, and the update costs what it did, in time and bytes |
| E14 | C#: `delete from users` with no `where`, run once before the event was bound, and again after; a table `without rowid`; a column added later with a default; a computed column that is `stored`; a `real` column given 5; a `datetime` and a `bool` column | the event runs, with every row; its rows; the default in `!old`; its value in both; 5.0; what a select gives, in both |
| E14b | C#: a computed column that isn't `stored`: read from the event's row; an event on it; a `before` event on one that is `stored` | the step stops, and the error names the column and `stored`; refused, at build and at run; refused |
| E14c | C#: `insert or fail` of three rows, where the third is taken; the same with no `or fail` | the event runs with two rows, and the step's error goes up; no event |
| E15 | C#: an update of so many rows that they take more than there is room for | the step stops and says so, and no row is changed |
| E16 | C#: an event on a table or a column that isn't there | the build says so, and names the ones there are |
| E16b | C#: the small provider of row 35, which gives no old values; an update with a new value and with the same | the goal runs both times, `!old` is empty, and no warning |
| E18 | C#: events in an app for each request, a thousand of them on a thousand users' databases | the actor's lists of events don't grow with the users |
| E19 | C#: a file somebody made, with a trigger that writes in the table of setup steps, one that changes a row of a table with an event, and a view | can't write there; the event runs with that row too; the view can be read |
| E20 | C#: two connections from the pool, and an event bound after both were made; a statement that fails halfway | heard on both; its rows start nothing, then or later |
| E21 | C#: a `before delete` on `users`: `insert or replace` on a row that is there; `insert or update`; a new row; the same event on `orders`, and a delete from `users` that takes orders with it | stopped, and the error says `insert or update`; goes through; goes through; the event runs first |
| E22 | C#: an event with no data source, a write in `users/5`, and `users/6` open too | the goal has only 5's rows |
| E23 | C#: a sensitive column in the rows, written out by the goal; waits for a column that can hold a secret | `****` |
| E17 | an `insert` in a setup goal, with an event on that table | the goal doesn't run |

E6 to E8 stand on stage 3, so they are written with it.

## Stage 2: columns, and SQL from a file or a variable

- `get columns in users` answers each column: its name, its plang type, whether it may be empty, whether it's the key. `get tables` the same way.
- **SQL in a file of its own:** `query sql/report.sql, minPrice=9`, with `@minPrice` in the file. **The file is read when the step runs, so it can be changed with no new build** (Ingi, 2026-12-28: "It just changes the SQL file. That's really, really good"). The `.pr` holds the file's name, never its SQL. The build checks the file as it is then, and stops when the step gives no value for a name in it; a name added later with no value in the step is the step's error at run.
- **SQL out of a variable,** with the tables it may touch: `query %sql%, allow users, products` (Ingi: "Yes, so we need that"). With no list the step stops, and the build warns, as `call` does in `allow-list`. The database says which tables a statement touches, never a look at its text. A file whose name is a variable needs the list too.
- **An update from what was sent** (Ingi: "that's good"): `update users with %form% where id=%id%, name=fullName, phone`, which says its columns as an insert does.
- A select's answer is a table that knows its columns, so `%user.nmae%` stops the build. A step that sets a column the table doesn't have is allowed, and the build can warn that it makes a new one (108). What a schema does for a value today (`Documentation/v0.2/schema.md`) does this for a row from `return 1`.

## Stage 3: transactions, and several databases together

```plang
MoveOrder
- begin transaction on data, users/%user.id%
- insert into users.orders, product=%product%
- update products, set stock=stock-1 where name=%product%
```

- **Until this stage is built, a step that asks for a transaction stops the build** (198), by lines in `execute.examples.md` and `module.notes.md` that write it as `begin transaction` in SQL. They point at `db.begin` when it comes, and the refusal's words go.
- **The goal's end ends it** (Ingi, 2026-12-28: "the user doesn't really need to close the transaction"). The goal went well: everything is saved. An error nobody handled: all of it is undone. `end transaction` can still be written, to end it sooner.
- `begin transaction, on rollback call goal Refund`: it belongs to `begin transaction` (Ingi, 2026-12-28). And a `rollback` step, as v0.1 has.
- What the goal has already written out has left before the save. `end transaction` before that step, when whoever gets the answer reads the data at once.
- **The goals it calls take part in it.** One of them that says `begin transaction` on the same data source joins the one that is open, where v0.1 gave an error. A call in parallel has a run of its own and isn't part of it.
- **What closes it** (Ingi: "dispose method should close the transaction if it's open"): the transaction is disposable, and lies on its goal's frame (`call.SetItem<T>`, which is there). A dispose can't know how the goal went and can't answer an error, so the two are told apart: the goal's end saves, and its error, if the save fails, is the goal's answer; the dispose undoes whatever is still open (a cancel, an exception, the app stopping). A frame doesn't dispose what lies on it today (`call/this.cs`, `DisposeAsync`), which is behaviour inside the locked core, with no new member.
- **Several databases:** SQLite's `attach`. In v0.1 only the first could hold a variable in its name; here any can. What SQL calls each one is its name up to the variable (`users`). Two in one transaction that would be called the same are refused, and what they're called is made of small letters, digits and `_` only, since it goes into the SQL (security). They have to be of the same kind: a transaction over SQL Server and SQLite is refused.
- **A crash in the middle of a save:** the fast mode is fine (Ingi, 2026-12-28), and the docs say what it can do. In the fast journal mode (WAL, which v0.1 and plang's store use), a transaction over several files is saved whole in each file, but if the machine dies in the middle of the save, one file may have it and the other not (sqlite.org/lang_attach.html). The older mode saves all or nothing, and there readers wait for writers.
- **What writing the tests showed** (the architect's, not gone through with Ingi):
  - **A goal that says `begin transaction` is saved whole or undone whole, also inside another's.** When it joins one that is open, and fails, and the goal that called it handles the error, only its own part is undone and the outer one goes on. Without this, half of what it did would be saved. Databases have it (a savepoint).
  - **It takes the place to write at once** (`begin immediate` in SQLite). One that reads first and writes later is refused when somebody else wrote in between, and waiting doesn't help (sqlite.org/lang_transaction.html).
  - **A call in parallel that writes to the same database stops with an error.** It would wait for the transaction, and the transaction waits for the call, for ever.
  - **A goal that stops to wait for a person's answer** (an `ask` over a message channel) can't keep a transaction open meanwhile. The step stops and says to end the transaction first, and the build warns.
  - **A step on a data source that isn't in the transaction** is saved at once, whatever happens to the rest. A log is kept that way. The build warns, since it can be a mistake.
- **A transaction holds the one place there is to write in SQLite** until its goal ends. So a goal that asks an llm in the middle of one keeps every other writer waiting. The build could warn.

## Stage 4: other databases

```plang
- load 'sqlserver.dll'
```

- A database is a provider in a DLL, which `code.load` already loads. The module isn't changed for a new one.
- **PostgreSQL first, to prove that the module works on more than one database, and last of everything, when the rest works** (Ingi, 2026-12-29). SQL Server, MySQL and MariaDB, and Oracle after it.
- **What it has to prove,** since these stand on SQLite's own ways today:
  - What a statement does, and which tables and columns it touches: SQLite's authorizer says it. I know of nothing like it in PostgreSQL, so its provider needs a way of its own, for the security as much as for the `.pr`. Never a look at the SQL's text: the login has only the rights the app needs, a select runs in a transaction that can only read, and a statement has a time limit (security). Until that is there it has `select`, `insert`, `update` and `delete` as plang builds them, and `execute`, SQL from a file or a variable and events are refused.
  - Which rows changed, with old and new: SQLite calls plang for each row (201). PostgreSQL 18 gives both from the update itself (`returning old.phone, new.phone`, postgresql.org/docs/18/sql-update.html).
  - The build's check, which has no database in memory there.
- **So from stage 1 on the module asks its database questions, and never how it knows:** what does this SQL do, what does it touch, is it right, which rows changed. "Authorizer" and "trigger" are words in SQLite's class and nowhere else. A database that can't answer one says so, and the build says so (row 35).
- **The connection string** (Ingi, 2026-12-29, as v0.1 does it). `create data source shop, postgresql` says no more than that, and plang asks the person for the string:
  - It's asked for as a secret, through the ask the llm's key uses (`module/llm/setting/IKey.cs`), with an example that the provider has. The llm never sees it, and neither does the `.pr`.
  - **The secret in it is marked as sensitive** (Ingi, 2026-12-29). Hiding only that part means the string has to be parsed, and Ingi wants to look at that when we come to it. Until then the whole string is the secret.
  - plang tries to connect with it. When that fails, it says why and asks again. v0.1 printed the whole string in that error, password and all (`ModuleSettings.cs`, `SetDatabaseConnectionString`). Here the error never has it (the architect's).
  - When it works it's saved in the settings database, on the data source's own row (that it's on that row is the architect's).
  - **Only `create data source` asks, when it's built and when it runs in `Setup`, and never a later step** (the architect's). In a web app the one who'd be asked later is a visitor. Whichever of the two comes first asks, and the other finds it saved.
  - A saved string that stops working is kept, and the step stops with an error: the database may only be down (the architect's).
- **The check at build** is each provider's own (Ingi, 2026-12-28). One way for it is to have the developer's own test database prepare the SQL and not run it. A provider that couldn't check says so, and the build warns and goes on.
- The columns come from the database itself, since not every table there is made by our Setup.

## Later, from v0.1, each to be asked for

- **The history of every change:** not here. Ingi, 2026-12-28: "I think we will implement this differently in ... runtime 2. So let's wait with that."
- A limit on how many rows of one select are kept in memory, as a setting with a large default (security).
- A limit on how large one database may grow, as a setting (security asked for a fixed one; a number nobody chose would stop a program that works).
- A column of the type secret, so what it holds stays hidden when it's read back.
- SQLite extensions, running all of Setup again while an app is being made, and a step that shows the app's data sources.
- **Exact amounts in SQLite** (a note only; Ingi, 2026-12-28: "it's not a concern now"). SQLite has no exact decimal of its own: a number with a point is kept as a double. Its own decimal functions aren't in the usual build (sqlite.org/floatingpoint.html). Other databases have the type.

## Tests, stage 1

**plang, in words, in `test/plan/db/`** (each app has its `Setup.goal`; the database is in memory):

| # | What | Expected |
|---|---|---|
| 1 | `insert into users, name="Anna", write to %id%`; `select * from users where id=%id%, return 1, write to %user%` | `%user.name%` is Anna, `%user.id%` is `%id%` |
| 2 | `select everything from user where the age is larger than 10`, and the same in Icelandic | the rows over 10 |
| 3 | `select count(*) from users, return 1, write to %count%` | a number |
| 4 | `return 1` where no row is | empty |
| 5 | `update` that changes a row, one that changes none, one that says that's fine | the number of rows; stops with `NoRowsAffected`; goes on |
| 6 | `delete` that takes a row, and one that takes none | the number of rows; 0, and goes on |
| 7 | insert or update on a row that isn't there, then on it again | one row, the same id both times |
| 8 | a list of three into `products`, a field to a column of another name and one column from a variable; a form into `users` with a `role` nobody named | three rows, each with an id of its own; a row with no role |
| 9 | `where name contains apple` | Apple juice and Red apple; `%name%` as `50%` finds only what holds `50%` |
| 9b | `where name starts with apple`; `ends with apple`; each with `50%` in a variable | Apple juice; Red apple; `50% off` and never `500 grams` |
| 9c | `where name does not contain apple`, `does not start with`, `does not end with`, one row with no name | the others, and the row with no name each time, as in `if` |
| 9d | `like '%apple%'` in a step, `%apple%` set and not set; `like '\%apple\%'`; `like 'apple%'` | the build stops and says what to write, both; Apple juice and Red apple; Apple juice |
| 9e | `insert into users, name=%name%, search=%name.ToLower()%` with `JOSÉ`, `ÞÓRÐUR` and `ЖАННА`; `where search contains %word.ToLower()%` with `José`, `Þórður` and `Жанна`; `where name contains josé` | each found; not found, as SQLite has it (167) |
| 10 | `where id in %ids%`, with three and with none | the three; nothing |
| 11 | `%name%` holds `'; drop table users; --` | saved and read back as it was |
| 12 | a number, a yes/no, a datetime, a text and an empty value in and out | each comes back as its type |
| 12b | `orders` with a column called `count`; `%order.count%`, `%order[2].count%`, `%order!count%` | the first row's; the third's; the number of rows |
| 12c | `%order!first%`, `!last`, `!random`, `!all`, and `%order!column.list%` | a row each; all of them; the columns, each its name and type |
| 12d | `foreach %order%`; `first of %order%`; a sort and a filter on it | each row; the first row; a table of its rows |
| 12e | the same as 12b and 12c on a csv file | the same |
| 12f | on a csv: `%row.count%` with a column `count`, and in a row without one; `if %row% is dict` | the column's; an error that names the columns; false |
| 12g | `set %row.total% = 5`, then the table it came from; `set %products[0].total% = 5`, then `%products[1].total%` and `%products[1].totl%`; `add` of a row with a new name | one more column in the row, none in the table; empty, and an error; the table has the column |
| 13 | `create data source users/%user.id%, setup goal UserTables` in `Setup`; two users, the same insert | each reads only its own |
| 13b | `delete data source users/%user.id%`, answered `y`, then `n` for another user, then a select and an insert for the first | the first user's rows are gone and the new row is alone there; the second's are all there, and the step stopped |
| 14 | `set data source …` at the top, then two steps, then one that names `data`, then a call to a goal in another file, which calls one more | the first two in the user's, the third in `data`, both the called goals in the user's |
| 14b | the goal that called the one with `set data source`, in its next step | on `data` again; and on its own, when it had set one |
| 14c | a called goal that says `in data source data`, on a table both have | reads the main database's |
| 15 | `query` and `execute` with other SQL (`pragma table_info(users)`; `insert … select`) | the rows; the number of rows |
| 16 | Setup with a table and a column that are there already | goes on, and a warning for each on the `error` channel (the warning in C#) |
| 16a | an app whose `Setup` makes a table, a data source and a config file, started twice, the config file changed in between | its steps have run before `Start` the first time, and none of them runs the second: the config file is as it was changed |
| 16b | `select count(*)` and `select *` for a user nobody has written for | 0; no rows (that no file is made is row 24, in C#) |
| 16c | a step added between two others in `UserTables`, with an `insert` among the old ones; then a `select` for a user who has a database | the new one alone has run, and the inserted row is there once |
| 16d | a goal called by two goals, each with a data source of its own | each time the caller's |

**C#:**

| # | What | Expected |
|---|---|---|
| 17 | a step that says a column no table has; in a goal that sets a data source, a table only another one has; a Setup not built yet | the build stops and names the columns; names the data source that has it; says it's Setup |
| 17b | a goal that sets no data source, with a table that is in two of them; the same with `in data source data` in the step | the build warns and names both; no warning |
| 17c | a goal that sets none, with a table only the users' have: called under `users/5`; called with nothing set | builds; reads the user's; stops, names the data source that has it, and nothing is read |
| 17d | `%customer.id%` changed after `set data source users/%customer.id%`; a call in parallel, and then another `set` in its caller; a goal called on another actor | still the first customer's; the call keeps what it was called with; on `data` (69) |
| 17e | a called goal that sets a data source and then fails, and the caller handles it; one that is cancelled; one that runs out of time | the caller's next step is on its own, each time |
| 17f | an event on each step whose goal inserts into `log`, a table both have: with nothing said; with `in data source data` | in the user's; in the main one |
| 17g | `set data source users/%user.id%`, then an `ask` that waits, and the goal goes on in a new run | on the same user's |
| 17h | a sub app started from a goal that is on `users/5`, with a `users/%user.id%` of its own | on its own `data`, and nothing of its maker's is touched |
| 17i | a table added in `Setup`, now in two data sources, and a goal that isn't built again; a column dropped, that a saved step reads | the build warns; the step is built again, and the build stops when nothing fits |
| 18 | the llm's answer with a variable in `Sql`, with a `drop` under `db.select`, an `insert` under `db.query`, a `create` outside Setup | refused, and what the next question to the llm says |
| 19 | `attach`, `detach`, `vacuum into`, `load_extension`, `pragma foreign_keys=off`, `pragma writable_schema=1`, `pragma database_list`, `select 1; attach …` | refused in `query`, in `execute`, in Setup and in the build's own check, and no file is made |
| 19b | one connection from the pool: a `create`, then a `select` with a `drop` in it, then an `attach`; the same SQL prepared under `create` and asked for under `query` | the last two refused; refused. **The first test written** |
| 19e | one step run 1,000 times on a connection; the same SQL then under another action's list; more statements than a connection keeps; a value from the run before; the same SQL while its first answer is half read | prepared once; prepared again under its own list, and refused if that says so; the one used longest ago goes; never there; both answers are whole |
| 19f | what 10,000 rows of five columns weigh once read | well under what they weigh when each has its own names: a byte pin between the two states |
| 19c | `create temp table`, `create virtual table`, a view and a trigger, under `query` and `execute` | refused |
| 20 | the table of what Setup has run, in a `select`, an `insert`, a `drop`, an `alter … rename to`, a view, a trigger, in quotes and as `main.…` | refused, each |
| 20b | `create data source` with a path to `.data/setting/data.sqlite`, into `.data/.db/users/5`, through a link and through `../` | refused, each |
| 20c | a row in the list whose kind is `../x.dll` | the step stops, and nothing is loaded |
| 20d | a build of an app whose `create data source` has a path | no file is made |
| 21 | ids `aB` and `Ab`; `5` as a number and as a text; `5/`, `../7`, `a b`, an Icelandic letter in both its forms; `con` and `com1` | two folders; one; each its own, inside `.data/.db/users`; both in the code form |
| 21c | an id of 64 characters, all in the code form; one of 65; one of 10,000 | its own folder; stops, both, and no folder is made |
| 21b | `create data source Shop`; a path with a capital letter; `Old.sqlite` there and no `old.sqlite` | `shop`; lower case; stops, says to rename it, and nothing is made |
| 22 | an id that is empty, never set, a secret, a yes/no, a date, a list, a dict | stops, and no folder is made |
| 23 | a user's folder that is a link to another's, before the first use and swapped while in use | refused |
| 18b | `create data source` outside `Setup`; a setup goal that isn't there; one whose name is a variable; both `/Setup.goal` and `/setup/Setup.goal`; two data sources whose names have the same written parts; `create data source users/5` beside `users/%user.id%`; `users/%user.id%` with a path | the build stops each time, and says what to do |
| 18c | in the setup goal of `users/%user.id%`: a step that isn't a db step; `%user.role%`; a step that names `data`; `set data source`. The first and the last two in the setup goal of `archive` too | the build stops |
| 18d | an ordinary `call UserTables`; an event on each step whose goal says `drop table`, while a database is being set up; a goal named `Setup` that is sent to the app | stops at its first `create table`, and nothing is made; refused; never runs |
| 18e | one goal that sets up two data sources, and a step in it that fits only one of them | the build stops and names the other |
| 24 | 1,000 selects on ids nobody has; then one insert; then a select | nothing new on disk; one database; the row |
| 24b | two selects at once, for two users nobody has written for, with `insert into settings, owner=%user.id%` in the setup goal | each finds its own id, never the other's |
| 24c | signed in as 1, `set data source users/%customer.id%` with 5, then a first write; the same with `users/5` written out | in `users/5`, the setup goal's `%user.id%` was 5, both times |
| 25 | two steps that write to a new user's database at once | one database, its setup run once, both rows |
| 25b | a setup goal with an `insert`; an event on each step whose goal inserts into the same database | the setup runs once, nothing hangs, and the rows are there |
| 26 | a step that fails in the middle: in `Setup`; in a user's setup goal | loud, both; what ran before it stays, and the next start goes on from it; nothing of that run is saved, and it's tried again at that database's next use |
| 26b | the main database's folder deleted, and the app started again | its tables are made again, and the config file isn't |
| 26e | more users than 64, with memory free; with less than a fifth free; with the most set to 10 and to 1,000; no answer yet about the memory; a step that asks for a database while it's being closed; one in use when room is needed | all stay open; the one used longest ago goes, and no step on another waits for it; the setting holds, and never more than memory allows; 64; it waits and gets its rows; it stays |
| 26c | `delete data source users/5` with no input to ask on; with `%!ask.answer%` set to `y`; with an event on `ask` that answers `y`; with an input channel of the program's own, whose goal answers `y`; `%user.id%` changed while the question waits | nothing deleted, `PermissionDenied`, three times; deleted; the one that was asked about |
| 26d | the same for `data`, for a file somebody else made, for a user nobody has written for; with `users/5/mail` beside it; while another step is on it; in a build | refused, refused, `DatabaseMissing` and nobody asked; the mail is there; waits for it; nothing deleted and nobody asked |
| 27 | a setup step whose text is changed; a column added, dropped and added again with the same words | the changed one runs, and the build warned; all three have run, and the column is there |
| 27b | `create data source` with its path changed, and the app started again | the row in the system database says the new path, and there is one row |
| 28 | a table that is there and lacks a column the step names | the warning names the column |
| 29 | an endless query under a step's time limit, and one that is cancelled | stops on time, and the next step on that database works |
| 30 | a unique value twice, a missing required one, a foreign key to nothing | plang's own keys, and no value of the row in the message |
| 31 | a whole list with no column named; a column the table lacks; a row without a field the table needs, as the third of five | stops, and the build warned; the build stops; stops, and no row is saved |
| 31b | `where id in %ids%` with 40,000 of them; a list given to a `select` that says `in (@ids)` | they are found; refused, and says how it's written (117) |
| 32 | 100,000 ids from eight threads; a list and an `insert … select` | no two the same |
| 32b | an insert, and an upsert, whose new id another program's row has; an upsert that says that id itself | both stop with `ValueExists`, and that row is as it was; the row is changed |
| 33 | a secret as a value, by itself and inside a dict | saved whole; stops, and names it |
| 34 | 200 steps that write to one database at once | all saved, and no thread stands waiting |
| 35 | a provider that isn't SQLite (a small one in the test) | the actions ask only it, no action knows which one it is, and a SQLite data source in the same app still goes to SQLite. When it can't say which columns a statement touches, the build says so and nothing is made up; when it can't say what a statement does, the step is refused |
| 35b | `%order.count%` with no such column; `%order.prodct%`; both on a table with no rows | an error that says `%order!count%`; one that names the columns; the same |
| 35e | a select of 1,000 rows: after the step; after `%order.product%`, `if %order%` and `if %order% is empty`; after `%order[2]%`; after `!count`; after `!count` again | one row read; one; three; all; none more |
| 35f | half of the rows read, then an update of them all by another connection; the same in one transaction, and a delete | the rows as they were when the step ran, every one of them, each time |
| 35g | a select whose rows nobody reads, and its goal ends; the variable read by the caller; a cancel in the middle | its connection is back in the pool; every row is there; closed |
| 35i | more runs with an open select than the pool has connections; the pool's connections all held by statements that are running | all are read; stops with an error, and doesn't hang |
| 35k | a select half read, a write by another connection, then a second select in the same goal; rows with no end, at the goal's end; a stop between two rows, and then a read on | the second sees the write; the goal ends, and whoever asks for the rest gets an error; the rows go on |
| 35j | a select half read, and then an `ask` that waits | the connection is back in the pool, and every row is there afterwards |
| 35h | SQL that fails when it runs, with `on error` on the step | the step's own `on error` is asked, not a later step's |
| 35c | the `.pr` of `select *`, of `select name … where phone=…`, of a join, of an update, an insert and a delete that takes other rows with it | reads every column; reads `name` and `phone`; both tables; updates the column; inserts the ones the step names; deletes from both |
| 35d | the llm's answer that says itself which columns are touched | not taken: the database's are |

Each is red before the code. The builder measures row 2's kind, 20 of each in both languages, before anything else is built on it.

## Tests, stage 2

| # | What | Expected | Kind |
|---|---|---|---|
| 36 | `get columns in users`; `get tables` | each column's name, plang type, whether it may be empty, whether it's the key, `id` among them; the tables of Setup, and not the one that says which steps have run | plang |
| 37 | `query sql/report.sql, minPrice=9`, with `@minPrice` in the file | the rows over 9 | plang |
| 38 | the file changed after the build, with no new build | the new SQL's rows | C# |
| 39 | a name in the file the step gives no value for: there at build; added later | the build stops and names it; the step stops and names it | C# |
| 40 | the `.pr` of 37 | holds the file's name and none of its SQL | C# |
| 41 | `like '%apple%'` in a `.sql` file | finds the apples: a `%` in a file is only a `%` | plang |
| 42 | `query %sql%, allow users, products`: SQL on users; on orders; on orders through a join, a subquery and a view | rows; refused, and names `orders`, each time | C# |
| 43 | `query %sql%` with no list; `query %file%` with no list | the step stops and the build warns, both | C# |
| 44 | SQL out of a variable that deletes, that attaches, or is two statements | refused, as in rows 18 and 19 | C# |
| 45 | `update users with %form% where id=%id%, name=fullName, phone`, the form with a `role` | name and phone changed, `role` not | plang |
| 46 | `%user.nmae%`, `%users[0].nmae%` and, after `select name as title`, `%user.name%` | the build stops and names the columns there are | C# |
| 47 | `select *` after a column is added in Setup, with no other change | the new column can be read, and the build doesn't stop | C# |

## Tests, stage 3

| # | What | Expected | Kind |
|---|---|---|---|
| 48 | a transaction, two inserts, and the goal ends | both saved | plang |
| 49 | the same, and then an error nobody handles; one that the step ignores | none; both | plang |
| 50 | `end transaction`, then an error | what came before it is saved | plang |
| 51 | a `rollback` step; `on rollback call goal Refund` | nothing saved; `Refund` runs once, after the undoing | plang |
| 52 | a called goal inserts and has no `begin` | saved and undone with the caller's | plang |
| 53 | a called goal says `begin transaction`, fails halfway, and the caller handles it | its part is undone, the caller's is saved | plang |
| 54 | a called goal says `begin transaction` and goes well, and then the caller fails | all of it is undone | C# |
| 55 | `begin transaction on data, users/%user.id%`, a write to each, and then an error; and without the error | neither; both | plang |
| 56 | a transaction that reads a row while another program writes, and then writes | the other waits; no error | C# |
| 57 | a call in parallel that writes to the same database | stops at once with an error that says why, and nothing hangs | C# |
| 58 | an `ask` that waits for its answer, inside a transaction | stops, nothing saved, and the build warned | C# |
| 59 | a cancel, a step's time limit and an exception, each in the middle | undone, and the next writer gets its place | C# |
| 60 | a save that fails at the end (a foreign key that is checked at the save) | the goal's answer is that error, and nothing is saved | C# |
| 61 | a transaction over two kinds of database; over more databases than SQLite takes | refused before anything is written, in plang's words | C# |
| 62 | a step on a data source that isn't in the transaction, and then an error | that row is saved, the rest not, and the build warned | C# |
| 63 | an llm step inside a transaction | the build warns | C# |

## Tests, stage 4

**Every provider goes through the same tests:** rows 1–12, 30, 36 and 48–54 are written once and run on each database there is. The ones that need a server run where there is one (planghost), and never in the usual full run.

| # | What | Expected | Kind |
|---|---|---|---|
| 64 | a provider from a DLL loaded by a step | the steps run on it, and the module isn't changed | C# |
| 65 | the connection string, written out, in an error, in debug, in what the llm is sent and in the `.pr` | `****`, and never in the `.pr` | C# |
| 65b | `create data source shop, postgresql`, answered with a string that doesn't work and then with one that does; the app started again | asked twice, the first error says why and doesn't have the string; saved; not asked again | C# |
| 65c | a step on `shop` when its string is gone, and when the database is down | stops, and nobody is asked; the saved string is still there | C# |
| 66 | a build against a database with rows, on a goal that has a `delete` and a `drop` | nothing is changed there: SQL is prepared, never run | C# |
| 67 | a provider that can't check SQL | the build warns, says so, and goes on | C# |
| 68 | a table our Setup didn't make, with a key of its own | its columns are known at build, and an insert answers that key | C# |
| 69 | an app with its main database in one kind and its users' in SQLite | each step goes to its own | C# |

## Which patterns

| Pattern | Where |
|---|---|
| Saved data is the object, by its tags (1) | a data source's row is the data source |
| A choice belongs on the element (3) | the data source holds its database, and the database answers for itself; no `if sqlite` in an action, and no default provider for the whole app |
| Whoever names it finds it (4) | what `set data source` set lies on the goal's frame, or on a loop's item's, and a step looks outward from its own; the run that sets up a database is found the same way |
| The value answers (8) | a value on its way to the database is judged once, by `View.Send`; an action passes it on whole |
| The first asker loads it (11) | a select's rows, and the count of them; the build's databases in memory; a user's database at its first write; the kind of database at the data source's first use |
| One question, one answer (12) | the columns the writer sees, `get columns` gives and the check uses are one list; whether a setup step has run is answered by the store it did its work in, and nowhere else; which tables a statement touches is the database's answer as it prepares it, for the list, the `.pr` and the events alike |

## The locked core

**For the events, one:** a module's own nodes reached by name, in `Get` of `module/this.cs`. Ingi has said yes to it (202), and that they come before the actions (208).

**For stage 1, none.** A frame keeps the `set`s in its `property` and its open answers with `SetItem`, both there today (89, 90); that it disposes what lies on it is behaviour inside. A call on another actor would need one, so it's on `data` in stage 1 (69). The provider's line in `module/code/this.cs` is the one every module has. The app's start gains a call inside a private method, and `context.Setup` goes; neither is in the surface golden. A data source is the module's own type, under `module/db/type/`. `table` isn't among the locked value types; its write in plang's own format is, and doesn't change. That it becomes a kind of `list` may show in the surface golden, and is then pinned with decision 75. If a row's type can't be a schema as it is, that comes to Ingi first.

## Open

1. What the tests of stage 3 showed: the five points marked the architect's there.
2. The connection string, both when stage 4 comes: whether only the password in it is hidden (Ingi: "let's look at that when we come to it"), and how a server gets it when nobody is there to answer. For the llm's key that is an environment variable.
3. The names of the actions Ingi hasn't named, none of them in stage 1. My suggestions: `db.describe` (the columns of a table, or the tables), `db.begin`, `db.end` and `db.rollback`.
