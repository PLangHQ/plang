# db

A step reads and writes a database, in SQL or in words, and the build says when the SQL is wrong.

**Status: a draft, 2026-12-28.** Ingi has said: DB before the web server, on planghost, the concept from v0.1 and none of its code, SQL checked at build in an in-memory SQLite, setup files, columns can be asked for, other databases can be used, each database's provider checks its own SQL, and a step can name its data source (a database for each user is the pattern plang recommends, not a requirement). What is marked "the architect's" below hasn't been gone through with him.

**How it's worked:** the heavier way for stage 1, since everything after it stands on its shape: security reads the plan first, and a review comes before stage 2. The other stages the lighter way.

## What the developer sees

```plang
Setup
- create table users, columns: name(text, not null), email(text, unique), created(datetime, default now)
- add column phone to users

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
- insert into orders, product=%product%, amount=%amount%, data source users/%user.id%
- select * from orders from data source users/%user.id%, write to %orders%
```

| | |
|---|---|
| `select nmae from users` | the build stops and names the columns `users` has |
| `write out %user.nmae%` | the build stops: a row of `users` has no `nmae` (stage 2) |
| `%name%` holds `'; drop table users` | it's a name like any other: a value never becomes SQL |
| a row that isn't there, `return 1` | `%user%` is empty |
| a new step at the end of `Setup` | runs once, at the next start |
| the first step that uses `users/5` | the database is made, and `SetupUser` runs on it |
| a new step at the end of `SetupUser` | runs once on each user's database, when it's next used |
| `%user.id%` is empty, or holds `../7` | the step stops: never a database shared by everybody, or somebody else's |
| `select * from orders`, and only the users' databases have `orders` | the build stops and names the data source that has it |

## Stage 1: SQLite

**The actions** (the architect's): `db.select`, `db.insert`, `db.update`, `db.delete`, and `db.execute` for the rest (create, alter, drop, index). They are the words a developer writes, and each answers something of its own: rows, the new row's id, how many rows. The llm writes the SQL, as in v0.1.

- **`Sql` holds no variable.** Each `%variable%` is a named parameter beside it, and goes to the database as a value. A variable in `Sql` is refused by the step's check. A list in `in (%ids%)` is a parameter for each.
- **Each database is one class,** a `[Code]` provider under `module/db/code/`, as `http` and `archive` have. It answers for itself: open, run, which tables and columns, and whether a piece of SQL is right. The actions never ask which database it is.
- **The types:** a column's declared type says what plang type its value is (a `datetime` column gives a datetime, not a text).
- **The file** (the architect's): a folder for each data source in the app's `.data`, which no step can read as a file, so a user is deleted by deleting one folder. plang's own store stays apart from them. Opened as plang's own store is (`store/sqlite/this.cs`): through the gate, a pool of its own, the folder its owner's alone. What two apps on one folder share is settled with the web server.
- **In a test** it's in memory and empty, and the app's Setup has run on it. A test never touches the real file.

**Data sources** (Ingi, 2026-12-28: "it needs to be able to find that data source"):

- A step names its data source, or it's the app's main one. In v0.1 a step that named none got whichever the builder had decided, which its own docs warn about. Here it always means the main one (asked).
- A data source is made in a setup file, by the file's first step. Its name can hold variables: `users/%user.id%`. The step finds it by the parts that are written: `users/%id%` in a step is the `users/%user.id%` of the setup file.
- **A variable in the name is one name:** never empty, never with a `/` or `..` in it. Otherwise whoever sends an id picks somebody else's database. Security looks at this first.
- A database is opened by the first step that uses it. Thousands of users mean thousands of files, so one that nobody uses is closed again. What an open one costs is measured.
- Which kind of database it is and its connection belong to the data source, so one app can have its main one in SQL Server and its users' in SQLite.

**Setup** exists: `goal/setup/this.cs` runs each step of `Setup.goal` once, and remembers it by its text.

- A table is made and changed only in Setup. Elsewhere the build refuses it, as v0.1 does.
- What a step did and that it ran are written together, or neither is. Today they're two writes. So each database keeps for itself which setup steps have run on it, and a new one runs when that database is next opened. v0.1 ran a user's whole setup file again after each change; here only the new steps run.
- An error is taken as fine today when its text holds "already exists" (`IsTolerableError`). The database says which error it is, never its text.
- v0.1's warning when a step that has run is changed, moved or removed comes along. A change is always a new step at the end.

**The build's check:**

- **The provider checks its own SQL** (Ingi, 2026-12-28: "Each database needs to know how to validate the SQL statement"). The build only asks it. What follows is SQLite's way.
- The first db step that is checked opens a database in memory, one for each data source, and runs the SQL of its setup file's db steps on it, nothing else of Setup. The rest of the build uses the same ones.
- Each step's SQL is prepared there, not run. What the database says goes back to the llm with the columns of the tables it named, and it answers again.
- **Better than answering again is knowing first:** the writer is shown the app's tables and columns when a db action is listed for the goal, as it's shown the app's `*.schema.json` files today (`BuildGoal/Properties.goal`).
- A Setup that isn't built yet is said as that, not as bad SQL.

## Stage 2: columns

- `get columns in users` answers each column: its name, its plang type, whether it may be empty, whether it's the key. `get tables` the same way.
- A select's answer knows its columns, so `%user.nmae%` stops the build. That's what a schema does for a value today (`Documentation/v0.2/schema.md`), so a row's type should be one, and nothing new.

## Stage 3: transactions

`begin transaction` … `end transaction`, and an error that nobody handled in between undoes all of it. As v0.1: it ends with the goal it began in.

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

The history of every change (`keepHistory`); SQL in a file of its own; SQL out of a variable, with a list of the tables it may touch; one select, or one transaction, over two databases.

## Which patterns

| Pattern | Where |
|---|---|
| A choice belongs on the element | the database answers for itself; no `if sqlite` in an action |
| The first asker loads it | the build's databases in memory; the app's own and each user's at the first step that uses it |
| One question, one answer | the columns the writer sees, `get columns` gives and the check uses are one list |

## The locked core

Nothing, as far as I can see. The provider's line in `module/code/this.cs` is the one every module has. If a row's type can't be a schema as it is, that comes to Ingi first.

## Open

1. Is a step that names no data source always on the main one? (asked)
2. Which other database first?
3. The id of a new row: v0.1 makes its own when it keeps history, else the database counts up. The first version lets the database count, unless Ingi says otherwise.
4. Tests for each stage are written when it's agreed.
