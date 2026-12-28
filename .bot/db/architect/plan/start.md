# db

A step reads and writes a database, in SQL or in words, and the build says when the SQL is wrong.

**Status: a draft, 2026-12-28.** Ingi has said: DB before the web server, on planghost, the concept from v0.1 and none of its code, SQL checked at build in an in-memory SQLite, setup files, columns can be asked for, and other databases can be used. What is marked "the architect's" below hasn't been gone through with him.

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

| | |
|---|---|
| `select nmae from users` | the build stops and names the columns `users` has |
| `write out %user.nmae%` | the build stops: a row of `users` has no `nmae` (stage 2) |
| `%name%` holds `'; drop table users` | it's a name like any other: a value never becomes SQL |
| a row that isn't there, `return 1` | `%user%` is empty |
| a new step at the end of `Setup` | runs once, at the next start |

## Stage 1: SQLite

**The actions** (the architect's): `db.select`, `db.insert`, `db.update`, `db.delete`, and `db.execute` for the rest (create, alter, drop, index). They are the words a developer writes, and each answers something of its own: rows, the new row's id, how many rows. The llm writes the SQL, as in v0.1.

- **`Sql` holds no variable.** Each `%variable%` is a named parameter beside it, and goes to the database as a value. A variable in `Sql` is refused by the step's check. A list in `in (%ids%)` is a parameter for each.
- **Each database is one class,** a `[Code]` provider under `module/db/code/`, as `http` and `archive` have. It answers for itself: open, run, which tables and columns, and whether a piece of SQL is right. The actions never ask which database it is.
- **The types:** a column's declared type says what plang type its value is (a `datetime` column gives a datetime, not a text).
- **The file** (the architect's): one database for each app, in the app's `.data`, which no step can read as a file. Opened as plang's own store is (`store/sqlite/this.cs`): through the gate, a pool of its own, the folder its owner's alone. What two apps on one folder share is settled with the web server.
- **In a test** it's in memory and empty, and the app's Setup has run on it. A test never touches the real file.

**Setup** exists: `goal/setup/this.cs` runs each step of `Setup.goal` once, and remembers it by its text.

- A table is made and changed only in Setup. Elsewhere the build refuses it, as v0.1 does.
- What a step did and that it ran are written together, or neither is. Today they're two writes.
- An error is taken as fine today when its text holds "already exists" (`IsTolerableError`). The database says which error it is, never its text.
- v0.1's warning when a step that has run is changed, moved or removed comes along. A change is always a new step at the end.

**The build's check:**

- The first db step that is checked opens a database in memory and runs the SQL of Setup's db steps on it, nothing else of Setup. The rest of the build uses the same one.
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
- **The check at build** (asked, 2026-12-28): SQLite in memory can't check another database's SQL, and v0.1 takes it as written. The provider checks it on the developer's own test database, prepared and not run. With no connection, the build warns and goes on.
- The columns come from the database itself, since not every table there is made by our Setup.

## Later, from v0.1, each to be asked for

More than one database in an app, and one for each user (`users/%user.id%`); the history of every change (`keepHistory`); SQL in a file of its own; SQL out of a variable, with a list of the tables it may touch; one select over two databases.

## Which patterns

| Pattern | Where |
|---|---|
| A choice belongs on the element | the database answers for itself; no `if sqlite` in an action |
| The first asker loads it | the build's database in memory, the app's own at its first step |
| One question, one answer | the columns the writer sees, `get columns` gives and the check uses are one list |

## The locked core

Nothing, as far as I can see. The provider's line in `module/code/this.cs` is the one every module has. If a row's type can't be a schema as it is, that comes to Ingi first.

## Open

1. May the build connect to the developer's test database? (asked)
2. Which other database first?
3. The id of a new row: v0.1 makes its own when it keeps history, else the database counts up. The first version lets the database count, unless Ingi says otherwise.
4. Tests for each stage are written when it's agreed.
