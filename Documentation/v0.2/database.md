# The `db` module

For someone changing the runtime. What a goal writer sees is [`doc/databases.md`](../../doc/databases.md).

## Where it is

| Under `PLang/app/module/db/` | |
|---|---|
| `select.cs`, `insert.cs`, … | the actions: `query`, `select`, `insert`, `upsert`, `update`, `delete`, `execute`, `create`, `alter`, `drop`; and for data sources `source` (create), `set`, `remove` (delete) |
| `source/` | a data source: its name, the app's list of them, which one a step is on |
| `code/IDatabase.cs` | what a database answers. `code/Sqlite.cs` implements it |
| `code/sqlite/this.cs`, `list/` | one database, its setup and its connections; the ones that are open |
| `code/sqlite/allow/` | what the SQL of each action may do |
| `code/sqlite/statement/` | one statement: values in, rows out |
| `code/sqlite/medium/` | where a database is: a file, memory, a build's memory |
| `code/sqlite/mark/`, `id/`, `folder/` | which setup steps have run; a row's id; the folder, which only its owner can open |
| `touch/`, `schema/`, `*.Build.cs` | what the build knows and refuses |

Outside it: `type/table/` with its `row` and `column`, `goal/setup/` (`Setup` at the app's start), and `goal/step/this.Validate.cs` (a text the answer writes that the step doesn't say, a data source's name among them). Tests are in `PLang.Tests/Modules/App/Modules/db/` and `test/plan/db/`, what the llm is taught in `os/system/modules/db/`, speed in part `db` of `Tools/Bench/run.sh`.

## Rules a change keeps

- **The module asks its database questions, and never how it knows:** what a statement does, what it touches, whether it is right. SQLite's words (authorizer, pragma) stay in SQLite's classes. A database that can't answer says so.
- **An action hands itself to its data source**, and the data source hands it to its database, found by its kind's name in the code registry. No action branches on a database's kind, and there is no `[Code]` slot: one app can have two kinds.
- **What a statement may do belongs to the statement, not the connection.** Its action's list is set before each prepare and each read; a pooled connection refuses everything. A kept statement is never used under another action's list.
- **`Sql` holds no variable.** A value is a named parameter and passes `View.Send` on its way in. A value with no text of its own (an encrypted one, a key) stops the step: a column could not give it back.
- **A run has at most one open answer**, and any db step reads it to its end before it runs. A connection is held while a step runs or its answer is open.
- **A table is as it was when its step ran.** Its rows are read when asked for, and a row is kept as its values alone until somebody asks for the `row`.
- **The data source a `set` chose lies on the frame** (a goal's, or a loop item's), with the step it was said in, so a saved run keeps it and a goal in parallel never sees a later one.
- **A cache key with no name holds the data source** the action is on.
- **A setup step is known by the hash of its words**, and its mark is kept where the step did its work: in the database it changed, in one transaction with the change, or else in the app's store.
- **A file is opened through the permission gate** and looked at again right before SQLite opens it. A path never lies in `.data`; a name's variable is one folder, written so that nothing in a value reaches outside it.
- **A database's error is plang's own, by its code.** Its own words can hold a row's values and go to debug alone.
