# db

A step reads and writes a database, in SQL or in words, and the build says when the SQL is wrong.

**Status: a draft, 2026-12-28. The tests of all four stages are in, and what Ingi still has to say is under Open.** Ingi has said: DB before the web server, on planghost, the concept from v0.1 and none of its code, SQL checked at build in an in-memory SQLite, setup files, columns can be asked for, other databases can be used, each database's provider checks its own SQL, and a step can name its data source (a database for each user is the pattern plang recommends, not a requirement). What is marked "the architect's" below hasn't been gone through with him.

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

And a database for each user, with a setup file of its own:

```plang
SetupUser
- create data source users/%user.id%
- create table orders, columns: product(text, not null), amount(number), created(datetime, default now)

AddOrder
- set data source users/%user.id%
- begin transaction
- insert into orders, product=%product%, amount=%amount%
- select * from orders, write to %orders%
- select * from products from data source data, write to %products%
```

| | |
|---|---|
| `select everything from user where the age is larger than 10` | the builder writes `select * from users where age > 10` |
| `select birthday from users`, and there's no such column | the build stops and names the columns `users` has |
| `write out %user.nmae%` | the build stops: a row of `users` has no `nmae` (stage 2) |
| `%name%` holds `'; drop table users` | it's a name like any other: a value never becomes SQL |
| a row that isn't there, `return 1` | `%user%` is empty |
| a new step at the end of `Setup` | runs once, at the next start |
| `users` has an `id`, though Setup never says so | every table has one, and plang makes each row's id |
| the first step that writes to `users/5` | the database is made, and `SetupUser` runs on it |
| a `select` from `users/9`, which nobody has written to | finds nothing, and makes nothing |
| a new step at the end of `SetupUser` | runs once on each user's database, when it's next used |
| `%user.id%` is empty, or holds `../7` | the step stops: never a database shared by everybody, or somebody else's |
| `select * from orders`, and only the users' databases have `orders` | the build stops and names the data source that has it |

## Stage 1: SQLite

**The actions.** Ingi, 2026-12-28: "it's very well defined which is select, which is update, and so on".

| Action | Answers | |
|---|---|---|
| `db.select` | the rows | Ingi |
| `db.insert` | the new row's id | Ingi |
| `db.update`, `db.delete` | how many rows | Ingi |
| `db.query` | rows, from any other SQL that only reads (`explain`, `pragma table_info`) | Ingi |
| `db.execute` | how many rows, from any other SQL that changes something | Ingi |
| `db.create`, `db.alter`, `db.drop` | nothing | Ingi, 2026-12-28: "create, alter, and drop is the right actions" |

- `create`, `alter` and `drop` are SQL's own words, and each takes whatever SQL lets it: a table, an index, a view, a column, a foreign key. So there's no action for each thing that can be made, and a new one needs no new action. The rule that only a setup file changes the structure is then about three actions.
- **An action holds what it says.** SQL that deletes, under `db.select`, is refused, and so is SQL that creates something under `db.execute`. The provider says what a statement does, never a look at its text. For SQLite that's to be tried first: SQLite itself can say whether a statement only reads, and what it's about to do (its authorizer), and whether we reach that from C# isn't checked yet.
- SQLite can't add a foreign key to a table that is there; the table has to be made again and its rows moved. What the llm is told about that is SQLite's provider's to say.
- **The step says what is meant, and the llm writes the SQL** (Ingi, 2026-12-28: "the builder should fix the SQL from the user ... which is not a valid SQL statement, but the intent is there"). It sees the tables and columns, so `user` becomes `users` and `larger than` becomes `>`. It never makes up a column: one that nothing in the table fits stops the build. The build shows the SQL it wrote, so a wrong guess is seen. It's taught and measured, in English and Icelandic, and no code looks for a word in the step.

- **`Sql` holds no variable.** Each `%variable%` is a named parameter beside it, and goes to the database as a value. A variable in `Sql` is refused by the step's check. A list in `in (%ids%)` is a parameter for each.
- **Each database is one class,** a `[Code]` provider under `module/db/code/`, as `http` and `archive` have. It answers for itself: open, run, which tables and columns, and whether a piece of SQL is right. The actions never ask which database it is.
- **The types:** a column's declared type says what plang type its value is (a `datetime` column gives a datetime, not a text).
- **The file:** no step can read `.data` as a file. Opened as plang's own store is (`store/sqlite/this.cs`): through the gate, a pool of its own, the folder its owner's alone. A user is deleted by deleting one folder. What two apps on one folder share is settled with the web server.
- **In a test** it's in memory and empty, and the app's Setup has run on it. A test never touches the real file.

**The id** (Ingi, 2026-12-28: "when you define a table in the setup, you never really need to define the ID column. ID column is always there"):

- Every table made in a setup file has `id`, a whole number and its primary key, also when the table has a key of its own (which is then unique). The llm sees the column, and no step has to name it.
- **plang makes the id, before the insert:** a snowflake, the time with a number of the process and a counter, as v0.1's `IdHelper` does. So rows in two databases never have the same id, and they can be put together. The history of every change will stand on it later; the history itself waits.
- Each row of a list, and each row of an `insert … select`, gets its own. `upsert` on a row that is there keeps that row's id and answers it.
- `insert into users, id=%id%, …` keeps the id the step gives.
- In somebody else's database a table has the key it has.
- An id has 19 digits, and a browser's JavaScript rounds a number that long. How it's written to a page is settled with the web server.

**Data sources** (Ingi, 2026-12-28: "it needs to be able to find that data source"):

- **`Setup.goal` is the data source `data`, with nothing said, and `data` is the default** (Ingi, 2026-12-28). A simple app never names one.
- **Which one a step uses:** the one it names; else the one set above it; else `data`. In v0.1 a step that named none got whichever the builder had decided, which its own docs warn about.
- **`set data source …` holds for the rest of its goal** (Ingi: "maybe at the top we would say set the data source … and then after that it just uses that one"), and for the goals of the same file that it calls. A goal in another file has its own, or `data` (the architect's, told to Ingi 2026-12-28): the build checks each file by itself, so it has to see in the file where the SQL goes.
- **Where it lies** (Ingi): its name is its folder under `.data/.db/`, so `users/%user.id%` is `.data/.db/users/5/`. A path can be given instead, and goes through the permission gate as any path does: `create data source archive, path /archive/old.sqlite`.
- Any other data source is made in a setup file of its own, by the file's first step. Setup looks only for `/Setup.goal` and `/Setup/Setup.goal` today (`goal/setup/this.cs`), so it has to find these too. Its name can hold variables: `users/%user.id%`. The step finds it by the parts that are written: `users/%id%` in a step is the `users/%user.id%` of the setup file.
- **A variable in the name is one name** (security, 2026-12-28; otherwise two users end up in one database):
  - It's a text, a whole number or a guid. Empty, a secret, a yes/no, a date, a list or a dict stops the step. A secret would give every user the folder `****`.
  - `aB` and `Ab` are two users, also where the file system says they're one. A small letter, a digit, `_` and `-` stand as they are in the folder's name, and anything else is written as `~` and its code. So `5` is still `users/5`, and a `/` or a `..` reaches nothing.
  - **The name is always lower case** (Ingi, 2026-12-28: "force lowercase on the plang level"): `Users/%user.id%` is `users/…`, and a path that is given is made lower case too. "If somebody wants to bring their own database … he would just have to rename it" (Ingi, 2026-12-28). A database that is there under a name with a capital letter, where the lower-case one isn't, stops the step, and the error says to rename it: otherwise an empty one would be made beside it with nothing said.
  - A capital letter in a variable's value (an id from another system) is written as a code in small letters, so the name is lower case and `aB` and `Ab` stay two users (the architect, for security; told to Ingi).
  - This is SQLite's, whose database is a file. Another database is a provider of its own and names things as it likes (Ingi, 2026-12-28: "that's a different code provider, so he can do what he likes").
  - `main` and `temp` are SQLite's own words, so no data source has them.
  - A link in place of a user's folder is refused. The file is opened through the gate, and looked at again right before SQLite opens it, as plang's store does.
- **Reading makes nothing.** A `select` from a database that isn't there reads one in memory with the setup file's tables and no rows, as plang's own store does (`blank` in `store/sqlite/this.cs`). The first write makes it. Otherwise somebody who tries a thousand ids leaves a thousand databases. Each read looks for the file anew, so the first write is seen by the next read; and the one in memory is that read's own, never shared by two names (security). A program that writes for whatever id it's sent still makes one for each: that check is the program's, and the docs say so.
- A database is opened by the first step that needs it. Thousands of users mean thousands of files, so one that nobody uses is closed again. What an open one costs is measured.
- Which kind of database it is and its connection belong to the data source, so one app can have its main one in SQL Server and its users' in SQLite.

**Setup** exists: `goal/setup/this.cs` runs each step of `Setup.goal` once, and remembers it by its text.

- A table is made and changed only in Setup. Elsewhere the build refuses it, as v0.1 does.
- What a step did and that it ran are written together, or neither is. Today they're two writes. So each database keeps for itself which setup steps have run on it, and a new one runs when that database is next opened. v0.1 ran a user's whole setup file again after each change; here only the new steps run.
- **A table or a column that is there already is a warning, never an error** (Ingi, 2026-12-28: "it should just note that it's a warning, basically"). The step counts as run, and Setup goes on. When the table that is there lacks a column the step names, the warning names that column, since nothing else would tell. Today `IsTolerableError` looks for "already exists" in the error's text. The provider answers instead whether it's there; SQLite gives no error code of its own for it, so its provider looks at the tables it has.
- v0.1's warning when a step that has run is changed, moved or removed comes along. A change is always a new step at the end.

**The build's check:**

- **The provider checks its own SQL** (Ingi, 2026-12-28: "Each database needs to know how to validate the SQL statement"). The build only asks it. What follows is SQLite's way.
- The first db step that is checked opens a database in memory, one for each data source, and runs the SQL of its setup file's db steps on it, nothing else of Setup. The rest of the build uses the same ones.
- Each step's SQL is prepared there, not run. What the database says goes back to the llm with the columns of the tables it named, and it answers again.
- **Better than answering again is knowing first:** the writer is shown the app's tables and columns when a db action is listed for the goal, as it's shown the app's `*.schema.json` files today (`BuildGoal/Properties.goal`).
- A Setup that isn't built yet is said as that, not as bad SQL.

**What v0.1 has that was missing here** (read 2026-12-28: its docs, its code and what was fixed in it):

- `insert or update` (upsert): an action of its own, `db.upsert` (Ingi: "Insert or update is its own action. I agree with that"). It answers the row's id.
- **A whole list or a form at once, and the step says what goes in which column** (Ingi, 2026-12-28: "it needs to define what columns it should write to. It also needs to ... be able to map"):
  - `insert %form% into users, name=fullName, email=netfang`: the column to the left, the field of the row to the right. `only name, email` when the names are the same.
  - A column can also get a value that isn't in the row: `insert %products% into products, name=title, price, store=%store.id%`.
  - A step that names no column stops, and the build warns, as `call` does without `allow`. A field the step doesn't name is left out: a `role` that somebody adds to a form goes nowhere.
  - The build checks the columns, since they're in the step. A field that isn't in the row is empty where the column may be empty, and where it may not, the step stops and names the field.
  - All the rows are saved or none. `update users with %form% where id=%id%, name=fullName` says it the same way.
- **No row was changed:** `update` stops with `NoRowsAffected`, unless the step says that's fine; `delete` doesn't (Ingi, 2026-12-28). In v0.1 both did.
- `return 1` with one column gives the value itself: `select count(*) from users, return 1, write to %count%` is a number.
- A list where SQL takes a list (`in (%ids%)`) is a parameter for each; an empty one finds nothing. Anywhere else a list or a dict is one value, its json.
- `like '%apple%'` looks like a variable. v0.1 found nothing and said nothing. The words (`where name contains apple`) are the way to say it, and the llm writes the `like`. What is looked for is always a parameter (`like '%' || @name || '%'`), so the SQL never holds a `%apple%`. In a `.sql` file a `%` is only a `%`. An escape character for all of plang (`\%`, as v0.1 has) has Ingi's yes (2026-12-28), and the words stay the usual way. It's in the variable's parser, so in the locked core, and a small branch of its own.
- **SQLite checks foreign keys only when told to,** for each connection. Always on; off only while a setup step makes a table again.
- **One writer at a time:** the others wait without holding a thread. v0.1 once had 45 of 64 threads asleep here at 100 requests a second.
- Two steps that use a new user's database at the same moment: one makes it, the other waits.
- **A setup step that fails is loud,** and nothing of that run is saved (Ingi: "they should fail out loud"), apart from what is there already. In v0.1 a failed change to a user's database went unseen for nine months.
- Setup files are built first, so the build knows the tables before any other goal needs them.
- The build warns when the step names a column the SQL doesn't use: the llm dropped it.

**What SQL can do on its own** (security, 2026-12-28; it tried SQLite's authorizer, which says before a statement runs what it's about to do):

- `attach`, `detach`, `vacuum into` and a loaded extension open files by themselves and would go round plang's permission gate. **A short list says what each action may do, and everything else is refused.** `query` may select, and read the pragmas that describe a table. A pragma that sets something is refused. That a statement only reads isn't enough to ask: SQLite says so of `attach` too.
- One statement at a time. `select 1; attach …` is refused.
- The same holds in the build's own database in memory, where a downloaded app's Setup would otherwise write files as whoever builds it, and in a file somebody gave us, whose triggers and views run when it's used (SQLite's own settings for that: defensive, `trusted_schema` off).
- Which setup steps have run is kept in the database, and no statement of a program may touch it.
- When the provider connects several databases for a transaction, it does so itself, by paths that have been through the gate.
- **A sent field's name is never put into SQL.** It's looked for among the table's columns, and one that isn't there stops the step.
- A step's time limit and a cancel stop a statement that is running. A cancelled token alone doesn't: SQLite has to be told (`sqlite3_interrupt`, or its progress handler).
- **A database's error is plang's own,** by the database's code for it (a value that is there already, one that is missing), since some databases put the row's values in their text. The database's own words go to debug.
- A value that goes into a database leaves the program, so it asks `View.Send` as any other does (`Documentation/v0.2/sensitive.md`). It comes back as plain text; a column of the type secret comes later.

## Stage 2: columns, and SQL from a file or a variable

- `get columns in users` answers each column: its name, its plang type, whether it may be empty, whether it's the key. `get tables` the same way.
- **SQL in a file of its own:** `query sql/report.sql, minPrice=9`, with `@minPrice` in the file. **The file is read when the step runs, so it can be changed with no new build** (Ingi, 2026-12-28: "It just changes the SQL file. That's really, really good"). The `.pr` holds the file's name, never its SQL. The build checks the file as it is then, and stops when the step gives no value for a name in it; a name added later with no value in the step is the step's error at run.
- **SQL out of a variable,** with the tables it may touch: `query %sql%, allow users, products` (Ingi: "Yes, so we need that"). With no list the step stops, and the build warns, as `call` does in `allow-list`. The database says which tables a statement touches, never a look at its text. A file whose name is a variable needs the list too.
- **An update from what was sent** (Ingi: "that's good"): `update users with %form% where id=%id%, name=fullName, phone`, which says its columns as an insert does.
- A select's answer knows its columns, so `%user.nmae%` stops the build. That's what a schema does for a value today (`Documentation/v0.2/schema.md`), so a row's type should be one, and nothing new.

## Stage 3: transactions, and several databases together

```plang
MoveOrder
- begin transaction on data, users/%user.id%
- insert into users.orders, product=%product%
- update products, set stock=stock-1 where name=%product%
```

- **The goal's end ends it** (Ingi, 2026-12-28: "the user doesn't really need to close the transaction"). The goal went well: everything is saved. An error nobody handled: all of it is undone. `end transaction` can still be written, to end it sooner.
- `begin transaction, on rollback call goal Refund`: it belongs to `begin transaction` (Ingi, 2026-12-28). And a `rollback` step, as v0.1 has.
- What the goal has already written out has left before the save. `end transaction` before that step, when whoever gets the answer reads the data at once.
- **The goals it calls take part in it.** One of them that says `begin transaction` on the same data source joins the one that is open, where v0.1 gave an error. A call in parallel has a run of its own and isn't part of it.
- **What closes it** (Ingi: "dispose method should close the transaction if it's open"): the transaction is disposable, and lies on its goal's frame (`call.SetItem<T>`, which is there). A dispose can't know how the goal went and can't answer an error, so the two are told apart: the goal's end saves, and its error, if the save fails, is the goal's answer; the dispose undoes whatever is still open (a cancel, an exception, the app stopping). A frame doesn't dispose what lies on it today (`call/this.cs`, `DisposeAsync`), which is behaviour inside the locked core, with no new member.
- **Several databases:** SQLite's `attach`. In v0.1 only the first could hold a variable in its name; here any can. What SQL calls each one is its name up to the variable (`users`). They have to be of the same kind: a transaction over SQL Server and SQLite is refused.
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
- **SQL Server, MySQL and MariaDB, PostgreSQL, Oracle.** Which comes first is Ingi's to say.
- The connection is a setting, and its password a secret.
- **The check at build** is each provider's own (Ingi, 2026-12-28). One way for it is to have the developer's own test database prepare the SQL and not run it. A provider that couldn't check says so, and the build warns and goes on.
- The columns come from the database itself, since not every table there is made by our Setup.

## Later, from v0.1, each to be asked for

- **The history of every change:** not here. Ingi, 2026-12-28: "I think we will implement this differently in ... runtime 2. So let's wait with that."
- A column of the type secret, so what it holds stays hidden when it's read back.
- SQLite extensions, running all of Setup again while an app is being made, and a list of the data sources there are.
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
| 10 | `where id in %ids%`, with three and with none | the three; nothing |
| 11 | `%name%` holds `'; drop table users; --` | saved and read back as it was |
| 12 | a number, a yes/no, a datetime, a text and an empty value in and out | each comes back as its type |
| 13 | `create data source users/%user.id%` in a setup file of its own; two users, the same insert | each reads only its own |
| 14 | `set data source …` at the top, then two steps, then one that names `data` | the first two in the user's, the last in `data`; a goal of the same file has the user's, one of another file `data` |
| 15 | `query` and `execute` with other SQL (`pragma table_info(users)`; `insert … select`) | the rows; the number of rows |
| 16 | Setup with a table and a column that are there already | goes on, and a warning for each |

**C#:**

| # | What | Expected |
|---|---|---|
| 17 | a step that says a column no table has; a table only another data source has; a Setup not built yet | the build stops and names the columns; names the data source; says it's Setup |
| 18 | the llm's answer with a variable in `Sql`, with a `drop` under `db.select`, an `insert` under `db.query`, a `create` outside Setup | refused, and what the next question to the llm says |
| 19 | `attach`, `detach`, `vacuum into`, `load_extension`, `pragma foreign_keys=off`, `pragma writable_schema=1`, `pragma database_list`, `select 1; attach …` | refused in `query`, in `execute`, in Setup and in the build's own check, and no file is made |
| 20 | a statement that touches the table of what Setup has run | refused |
| 21 | ids `aB` and `Ab`; `5` as a number and as a text; `5/`, `../7`, `a b`, an Icelandic letter in both its forms | two folders; one; each its own, inside `.data/.db/users` |
| 21b | `create data source Shop`; a path with a capital letter; `Old.sqlite` there and no `old.sqlite` | `shop`; lower case; stops, says to rename it, and nothing is made |
| 22 | an id that is empty, never set, a secret, a yes/no, a date, a list, a dict | stops, and no folder is made |
| 23 | a user's folder that is a link to another's, before the first use and swapped while in use | refused |
| 24 | 1,000 selects on ids nobody has; then one insert; then a select | nothing new on disk; one database; the row |
| 25 | two steps that write to a new user's database at once | one database, its setup run once, both rows |
| 26 | a setup step that fails in the middle of a new run, for `data` and for a user's | loud, nothing of that run saved, and it's tried again at the next start |
| 27 | a new step at the end of a user's setup file | runs once on that database at its next use, the older ones not again |
| 28 | a table that is there and lacks a column the step names | the warning names the column |
| 29 | an endless query under a step's time limit, and one that is cancelled | stops on time, and the next step on that database works |
| 30 | a unique value twice, a missing required one, a foreign key to nothing | plang's own keys, and no value of the row in the message |
| 31 | a whole list with no column named; a column the table lacks; a row without a field the table needs, as the third of five | stops, and the build warned; the build stops; stops, and no row is saved |
| 32 | 100,000 ids from eight threads; a list and an `insert … select` | no two the same |
| 33 | a secret as a value, by itself and inside a dict | saved whole; stops, and names it |
| 34 | 200 steps that write to one database at once | all saved, and no thread stands waiting |
| 35 | a provider that isn't SQLite (a small one in the test) | the actions ask only it; no action knows which one it is |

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
| 65 | the connection's password, written out, in an error, in debug and in the `.pr` | `****`, and never in the `.pr` | C# |
| 66 | a build against a database with rows, on a goal that has a `delete` and a `drop` | nothing is changed there: SQL is prepared, never run | C# |
| 67 | a provider that can't check SQL | the build warns, says so, and goes on | C# |
| 68 | a table our Setup didn't make, with a key of its own | its columns are known at build, and an insert answers that key | C# |
| 69 | an app with its main database in one kind and its users' in SQLite | each step goes to its own | C# |

## Which patterns

| Pattern | Where |
|---|---|
| A choice belongs on the element | the database answers for itself; no `if sqlite` in an action |
| The first asker loads it | the build's databases in memory; the app's own and each user's at the first write |
| One question, one answer | the columns the writer sees, `get columns` gives and the check uses are one list |

## The locked core

Nothing, as far as I can see. The provider's line in `module/code/this.cs` is the one every module has. If a row's type can't be a schema as it is, that comes to Ingi first.

## Open

1. Which other database first? (It doesn't hold stage 1.)
2. What the tests of stage 3 showed: the five points marked the architect's there.
3. The names of the actions Ingi hasn't named. My suggestions: `db.source` (which data source the steps after it use; in a setup file, which one the file is for), `db.describe` (the columns of a table, or the tables), `db.begin`, `db.end` and `db.rollback`.
4. Security reads the plan once more before stage 1, since decisions 28 to 38 came after its first read.
