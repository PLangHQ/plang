# Databases

For someone writing a program. The question this page answers: how does my goal keep rows and find them again?

A plang program has a database, SQLite, with nothing to install and nothing to set up. You make its tables in `Setup.goal`, and your goals read and write rows. If you keep [a database for each user](#a-database-for-each-user), write only for an id you have checked.

```plang
Setup
- create table users, columns: name(text, not null), email(text, unique), created(datetime, default now)
```

```plang
Start
- insert into users, name="Anna", email="anna@example.is", write to %id%
- select * from users where id=%id%, return 1, write to %user%
- write out %user.name%
```

`Setup` runs before `Start`, when the app starts. `plang build` doesn't run it.

## Tables

Each table has an `id` column that you never declare. plang makes the id of each new row.

A column is `text`, `number`, `bool` or `datetime`, and a value comes back as the type it went in as. A list or a dict saved in a column comes back as its json **text**, not as a list or a dict.

```plang
Setup
- create table users, columns: name(text, not null), phone(text), fax(text)
- add column city to users
- rename column phone in users to mobile
- drop column fax in users
- drop table old_users, if it is there
- create an index on email in users
```

## Setup runs each step once

Each step in `Setup` runs once in the whole life of the app, however often it restarts. That holds for every step, also one that saves a config file. What should run at every start belongs in `Start`.

- A new step runs at the next start, wherever you put it.
- A step whose words you change is a new step, and runs. The build warns when a step that was built is changed or removed.
- A table or a column that is there already is a warning on the `error` channel, and `Setup` goes on.
- A step that fails stops the start. What ran before it stays, and the next start goes on from the failed step.
- A database step is saved together with the mark that it ran. Any other step can run twice if the machine dies between the two or two programs start on one folder at once, and runs again if `.data/setting` is deleted.

## Read and write rows

You say what you mean, and the build writes the SQL. SQL itself works too. The SQL is in the built `.pr` file.

```plang
Start
- select everything from user where the age is larger than 10, write to %grown%
- select count(*) from users, return 1, write to %count%
- update users, set name=%name% where id=%id%, write to %changed%
- delete from users where id=%id%, write to %taken%
- insert or update users, email=%email%, name=%name%, write to %id%
```

A variable in a step is sent to the database as a value and never becomes SQL: a name such as `'; drop table users; --` is saved as those characters.

The build checks the SQL against your tables and stops at a column that isn't there.

| The step | Answers |
|---|---|
| `insert` | the new row's id |
| `insert or update` | the row's id, the old one when the row was there |
| `update` | how many rows. None is an error (`NoRowsAffected`), unless the step says `it is fine if no row changes` |
| `delete` | how many rows. None is fine |

`insert or update` needs a column that takes each value once (`unique`), or the row's id.

### A whole list or a form

Say which columns to write. `name=title` puts the field `title` in the column `name`.

```plang
Start
- insert %products% into products, name=title, price, store=%store.id%, write to %ids%
- insert %form% into users, only name, email
- update users with %form% where id=%id%, name=fullName, email
```

A field you don't name goes nowhere, so a `role` somebody adds to a form is not saved. The rows of a list are saved all or none.

### What a select answers

A select answers a table. A dot is always a column, and `!` is the table's own.

| You write | You get |
|---|---|
| `%orders.product%` | the column in the first row |
| `%orders[2].product%` | the column in the third row |
| `%orders.count%` | the column called `count` |
| `%orders!count%` | how many rows |
| `%orders!first%`, `!last`, `!random` | a row |
| `%orders!column.list%` | the columns, each its name and type |

`foreach`, `sort` and `filter` take a table as they take a list. With `return 1` the answer is one row, the value itself when there is one column, and empty when there is no such row. A csv file you read is the same table.

The rows are those the database had when the step ran.

In a template, ask for one row with `return 1` before you write `{{ user.name }}`. A column on a whole table renders as nothing, with no error.

### Words in a where

```plang
Start
- select * from products where name contains apple, write to %found%
- select * from products where name does not start with apple, write to %others%
- select * from users where id in %ids%, write to %chosen%
```

`contains`, `starts with` and `ends with`, and each with `does not`, work. A `%` in what you look for is only a `%`.

## A database for each user

`Setup` says what a data source is, and which goal makes its tables:

```plang
Setup
- create table products, columns: name(text), price(number)
- create data source users/%user.id%, setup goal UserTables
```

```plang
UserTables
- create table orders, columns: product(text, not null)
```

```plang
AddOrder
- set data source users/%user.id%
- insert into orders, product=%product%
- select * from orders, write to %orders%
- select * from products in data source data, write to %products%
```

`data` is the database `Setup` itself makes tables in, and a step that names no data source and has none set is on it.

**Which database a step is on:** the one it says (`in data source …`); else the nearest `set data source` on the call stack; else `data`.

- `set data source` holds for the rest of its goal and for every goal it calls, in any file. When the goal ends, its caller is back on what it had.
- In a loop it holds for that item's turn.
- A goal called on another actor is on `data`.
- A goal an event runs is on the data source of the step it ran for. A log kept in the main database says so: `insert into log in data source data, line=%line%`.
- A goal that says no data source, with a table that is in two of them, reads whichever its caller set. The build warns and names both.

**When a database is made.** The first step that writes to it makes it and runs `UserTables`. A `select` for a user nobody has written for finds nothing and makes no file. A step you add to `UserTables` later runs on each database when it is next used. All of a setup goal is saved or none of it.

A setup goal holds only database steps, and of your program's variables it sees only those in the data source's name. Every `create table` is in `Setup` or a setup goal.

**The name.** A variable is a part of its own between slashes: `users/%user.id%`, never `user-%id%`. Its value is a text, a whole number or a guid, of at most 64 characters; an empty one stops the step, so no database is ever shared by mistake. The name is made lower case, and `aB` and `Ab` are still two users.

A step that writes makes a database for whatever id it is given. **Check the id first.**

**The files** are in the app's `.data/.db/` folder, one folder for each database. No step reads them as files.

**A database somebody else made** has a path and no setup goal: `create data source old, path data/old.sqlite`. plang never makes that file, and the build doesn't know its tables, so it warns that they weren't checked.

### Delete a user's database

```plang
- delete data source users/%user.id%
```

The person who runs the program is asked first: `Delete the database users/5 and everything in it? It can't be brought back. (y/n)`. No step and no event answers for them. `n`, or nobody there to ask, stops the step with `PermissionDenied`. A job that runs with nobody there needs a goal that answers, set with `set input channel as Answer`. The next write makes a new, empty database.

## Testing

In `plang --test` every database is in memory and starts empty, and `Setup` has run on it. A test never touches your real database.

## Settings

| Setting | What it does |
|---|---|
| `%!db.setting.synchronous%` | `normal` (default): a power cut can lose the last saves and never harms the database. `full`: each save waits for the disk. Use it when you can't lose a row |
| `%!db.setting.open.max%` | the most databases that are open at once, for a server that is shared. Not set, the server's memory decides |

```plang
- set %!db.setting.synchronous% = "full"
```

## What surprises people

**Upper and lower case.** `contains`, `starts with`, `ends with` and `like` find `Apple` and `apple` alike, but only for the English letters, a to z. In every other language, and for a letter such as `é`, `ö`, `ñ` or `Ж`, upper and lower case are two different letters to SQLite: `contains josé` doesn't find `JOSÉ`. `=` tells `Apple` from `apple` too. To find a text whatever its letters, keep a copy of it in lower case and search in that:

```plang
- insert into users, name=%name%, search=%name.ToLower()%
- select * from users where search contains %word.ToLower()%, write to %users%
```

`lower(name)` in the SQL doesn't do it: that is SQLite's own, and it leaves `É` as it is.

**`like` and `%`.** `like '%apple%'` looks like a variable, so the build stops. Write `like '\%apple\%'` or `contains apple` for the word, and `contains %apple%` for the variable.

**A cache with a key you name** has no user in it. `cache for 5 minutes, key 'orders'` on a user's database is one answer for all of them. See [caching](caching.md#caching-a-database-step).

**A secret** you name in a step is saved as its real characters, and comes back as ordinary text, no longer a secret. A secret inside a dict stops the step.

**Encrypted values** can't be saved: the step stops with `ValueRefused`. Decrypt before the step, or save the value in a `.plang` file.

**Pictures** are saved as their bytes and come back as `binary`.

**Don't save a table to `.csv`.** It reads back as an empty table, with no error. Save to `.json` or `.plang`.

**Ids can be guessed.** An id says when it was made, so it is never a secret. An `insert or update` with an id from a request can change somebody else's row.

**Put a database back with the programs stopped.** Copying a file over one that is open isn't seen at once, and two programs on one folder can lose a row.

**A database somebody gave you** can hold triggers and views of its own. They run when you use it, held to the same rules as your own SQL. Whoever made the file can also write in it which setup steps have run, so don't trust a database that a user uploads.

**A data source can't be renamed or taken away.** Another name is another data source, and the old one stays in the app's list. When it has a path and the new one keeps it, the app stops at every start with `DataSourceTwice`.

**Say it is a database** when a name could be a file: `count the rows in orders`.

## Errors

| Key | When |
|---|---|
| `NoRowsAffected` | an `update` changed no row |
| `ValueExists` | a `unique` value is there already |
| `ValueMissing` | a `not null` column got no value |
| `RowMissing` | a foreign key points to a row that isn't there, or a row still pointed to is deleted |
| `DatabaseBusy` | something else held the database for too long |
| `DatabaseMissing` | a database that should be there isn't |
| `SqlRefused` | the SQL does something its action doesn't, such as deleting under `select` |

## Not in it

There are no transactions yet, no events on tables, no SQL from a file or a variable, and no other database than SQLite. `insert or replace` is `insert or update`.
