# Brief: events on tables

The plan is "Events on tables" in `start.md` beside this file, and decisions 70 to 87 and 201 to 207 in `summary.md`, with its table "Replaced". Read `Documentation/v0.2/events.md` too. Everything there is settled, with Ingi's yes to 202 and 207.

The chain is coder, builder, codeanalyzer, security, tester, docs. It goes the lighter way: one review, at the end. Security is in it since a `before` event is what guards a table. Nobody merges into runtime2: the architect starts that when this is through.

Not in it: transactions (rows E6 to E8 and the part of E9 inside one come with stage 3), and SQL from a file or a variable (stage 2). What else is found goes in the report.

## Coder

Take `origin/runtime2` in first, if it has moved.

**1. The door in the locked core** (202): in `Get` of `module/this.cs`, a name that is none of the module's own members and none of its actions, and that no item has, is looked for among the module's own nodes, by the class at `app.module.<module>.<name>.list`. That one door and nothing else in the core. If the surface golden moves, it's pinned again with 202 named. If it takes more than this, stop with the verdict `question`.

**2. The events,** until the tests are green: `EventTests` (28 cases) and the 14 plang tests in `test/plan/db/module/on/event/`, all at 59fb55f39. Two changes in them are yours:

- `ADeletedRowIsOnlyInOld` was written before 207. The deleted row is read by its columns too: `%user.name%` is "Anna", as `%user!old.name%` is. Rename it for that, with its line in `test/plan/db/start.goal`.
- E16b, a provider with no old values, has no test yet. Write it once there is a shape by which a database hands rows over: an update with a new value and with the same; the goal runs both times, `!old` is empty, no warning.

E23 waits for a column that can hold a secret. `PreupdateTests` shows what SQLite does (`.bot/db-stage1/coder/v39/result.md`): what a step of plang's shows is tested through that step, and it keeps only what plang stands on and no step shows.

**3. What is easy to get wrong:**

- **With no event listening, a step costs what it did.** This is what matters most: Ingi, "Fast fast fast". Whether anybody listens to a table is asked for every db step in every program, so it's found once for each kept statement and actor. An item's `on` takes in by itself what is bound later (`event/list/this.cs`, `Add` and `Join`), so holding it isn't holding an old answer.
- **A list for each user.** `event.list` keeps a list for each item it was asked about, as long as the actor lives. The table that is asked with is the data source as Setup writes it, and the table's name: never the values (203).
- **Nothing is thrown inside the hook.** SQLite calls it from its own code. What goes wrong there is kept, and stops the statement when it's back.
- **One reading of a column.** A select reads a value from the statement (`statement/column`), the hook hands over another thing to read from. The kinds of column are the same ones, so a `bool`, a date and a `real` are read in one place, whichever it comes from.
- **The old rows are the table's to give.** A table keeps a row as its values alone, so something put on a row is gone when the row is in a table (123).
- **A step is one event,** also when it inserts a list and so runs a statement for each row. An `upsert` tells of new rows as inserted and of changed ones as updated.
- **A `before` event's goal holds no connection and no turn to write** while it runs: it may write to the same database itself. One that is cancelled (`on.cancel`) cancels the step, as before any action.
- **What a statement touches is known from its preparing** (`allow/act`), the rows that go with others too. It's never read from the step's words, nor from the `.pr`.
- **An event that comes of a step is on the step's data source** (`source/list/this.cs`, `Event`): that is there already, and a second way to it isn't needed.
- **The data sources have a list** (`source/list/this.cs`), and `%!db.source["shop"]%` asks that one.
- A provider answers whether it can give old values. Nobody asks what kind it is.

**4.** `./dev.sh full` on your last commit, its counts and its reds by name. The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`. Say in the report how much slower `delete from users` gets when it goes row by row, for a table with an event on it.

## Builder

5. The words: `after phone in users is updated`, `after insert into orders`, `before delete from users`, `after select from salaries`, and one with `in data source shop`, each in English and Icelandic. It's the teaching of `on.event` that grows, with examples there. Read the whole prompt first, before a sentence is added.
6. Build the 14 tests, in the words they have. A word the builder can't take is said in the report, not changed without a word.
7. Measure, five builds each: the five above in both languages, and ten ordinary db steps that must build as before.

## codeanalyzer

8. The whole diff and every file it touches. The db part of the bench: an insert and a select with nobody listening have to stand where the last row in `Tools/Bench/record.md` from the same machine has them, in time and bytes. What has grown is told by its parts.

## security

9. Can a `before delete` or a `before update` be gone round by any step an app can write, and can the rows of one user's database reach another's event? The hook runs plang's code inside SQLite: what happens when a value there is huge, or the text isn't valid?

## tester

10. The few places where silence hurts, and only those (187): an event that isn't told of a row that changed; a `before delete` that is gone round; one user's rows handed to another's event; rows of a step that was undone starting a goal. All in one build and one run of the tests. If it goes well past ten minutes, say why.

A finding that changes no production code and hides no fault goes in the report with a pass.

## docs

11. `doc/databases.md` gets a part on events, with the examples in the plan; `Documentation/v0.2/database.md` and `events.md` what a developer of plang needs. The page says: a computed column has to be `stored`; a file's own triggers run, and the rows they change start events; another program on the same file starts none and isn't stopped by one, so what has to hold there too is a constraint in Setup; and an update of very many rows with an event on the table holds them all in memory, up to a limit.
