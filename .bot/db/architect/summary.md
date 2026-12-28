# db: the log

The plan is `plan/start.md`. A draft: being talked through with Ingi, nothing is built. Built on planghost.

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

## Replaced

| What | By | |
|---|---|---|
| "The build connects to the developer's test database" as a rule of the module | 5 | it's one way a provider can do it |
| `db.execute` for create, alter, drop and index | 8 | |
| "The first step that uses `users/5` makes the database" (told to Ingi) | 24 | the first that writes |
| "The database counts up the ids" in the first draft | 22 | |
| `update … with %form%, allow name, phone` (18) | 29 | the columns are named, not allowed |
| An escape character is asked about (21) | 30 | it has Ingi's yes, in a branch of its own |
| My exception for a database file that is there with a capital letter | 28 | |

## Open

The list is at the end of the plan.
