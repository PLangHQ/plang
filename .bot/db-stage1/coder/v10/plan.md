# Run 4: a program with a database of its own

The brief is `../../architect/plan/brief-run-4.md`; its point numbers are used here. No new member on the locked core.

## Shape

| What | Where | Pattern |
|---|---|---|
| `select`, `insert`, `create` | `module/db/*.cs`: hand themselves to the source | the action passes itself on whole |
| the data source `data` | `module/db/source/this.cs`: its name, its file, finds its database by the kind's name | one door |
| the database's contract | `module/db/code/IDatabase.cs` (`ICode`), shipped as `sqlite` | a type per kind |
| SQLite's | `module/db/code/Sqlite.cs`: the databases it has open, by file (or by a test's name for it), and the ids | whoever numbers it finds it |
| `%!db.setting.synchronous%` | `module/db/setting/this.cs` | as `archive.setting` |
| the id | `module/db/code/sqlite/id/this.cs` | one counter in the provider, so one in a process |
| Setup's run | `goal/setup/run/this.cs`, laid on Setup's own frame | a birth fact, not a search |

## Rows half read (6 to 11)

A connection has one open answer. After a select the connection itself lies on the nearest goal's frame. A db step first
disposes what it finds looking outward; a frame disposes what lies on it. Dispose reads the rest for at most five
seconds, or closes it when the run is cancelled; a second dispose does nothing. An answer read to its end gives its
connection back by itself. The pool has 16; when all are out it reads others' answers to their end, then waits as for a
busy database.

## Setup (14 to 22)

`setup.run` knows the step running and its mark's key. The marks are read once at the start, from the database and from
the store; a db action looks again inside its write transaction and saves the mark there. When no database marked the
step, the store does. `create` asks the nearest goal's frame for the run.

## Order

1. handle, connection, pool, answer, with their tests.
2. Lists of what may be done, the marks, a write transaction.
3. Provider, id, source, setting, the actions.
4. The frame's dispose.
5. Setup, `Launch`, `IsSetup`.
6. Points 27 to 30.
7. Teaching, bench, the two goals.
8. Mutations, bench, gate.
