# Brief: events on tables

The plan is "Events on tables" in `start.md` beside this file, and decisions 70 to 87 and 201 to 210 in `summary.md`, with its table "Replaced". Read `Documentation/v0.2/events.md` too. Everything there is settled, with Ingi's yes to 202, 207 and 208.

The chain is coder, builder, codeanalyzer, security, tester, docs. It goes the lighter way: one review, at the end. Security is in it since a `before` event is what guards a table. Nobody merges into runtime2: the architect starts that when this is through.

Not in it: transactions (rows E6 to E8 and the part of E9 inside one come with stage 3), and SQL from a file or a variable (stage 2). What else is found goes in the report.

## Coder

Take `origin/runtime2` in first, if it has moved.

**1. The door in the locked core** (202, 208): in `Get` of `module/this.cs`, a name that is none of the module's own members is looked for among the module's own nodes, by the class at `app.module.<module>.<name>.list`, and then among its actions, as today. With brackets it's the action, as today. That one door and nothing else in the core. A test walks every action of every module by its dotted name: each is reached as before, but `db.source`. The folders `build/goal/list` and `db/row/list` have such an address too and aren't nodes a program reaches, so they must not become it. If the surface golden moves, it's pinned again with 202 named. If it takes more than this, stop with the verdict `question`.

**Answers to v40:**

- **It's your B** (208; Ingi: `%!db.source%` is the data sources). An event on the action isn't lost, since the module's brackets reach it: `%!db["source"].on.start%`. That is read in the code (`Get` with `isIndex`), so show it by a test. `%!db.source.on.start%` is refused at build, by a test too. With this the five tests that waited are yours: three in C#, two in plang.
- **Who listens is asked at each run** (209): you're right, and what this brief said was wrong. Ask it as `Moments` does for a variable (`event/list/this.cs`): each bound event's `Item.Has(table)`, and the table's list is made only when one has it. Never a check of what type the item is. With nothing bound on a table it makes nothing.
- **An `after select` on a step that copies rows** is handed the step's own answer (210): yes.
- **An error on the way refuses the step at build,** and a hop that finds nothing goes on being a warning. The tables a path can name at build are the ones a db step's own check knows, from the same answer.
- **The small interface in the module `on`,** which a column answers: yes, it's the module's own.

**2. The events,** until the tests are green: `EventTests` (28 cases) and the 14 plang tests in `test/plan/db/module/on/event/`, all at 59fb55f39. Two changes in them are yours:

- `ADeletedRowIsOnlyInOld` was written before 207. The deleted row is read by its columns too: `%user.name%` is "Anna", as `%user!old.name%` is. Rename it for that, with its line in `test/plan/db/start.goal`.
- E16b, a provider with no old values, has no test yet. Write it once there is a shape by which a database hands rows over: an update with a new value and with the same; the goal runs both times, `!old` is empty, no warning.

E23 waits for a column that can hold a secret. `PreupdateTests` shows what SQLite does (`.bot/db-stage1/coder/v39/result.md`): what a step of plang's shows is tested through that step, and it keeps only what plang stands on and no step shows.

**3. What is easy to get wrong:**

- **With no event listening, a step costs what it did.** This is what matters most: Ingi, "Fast fast fast". Whether anybody listens to a table is asked for every db step in every program, at each run (209), so with nothing bound on a table it takes no memory and next to no time. A kept statement holds nothing of an actor's.
- **A list for each user.** `event.list` keeps a list for each item it was asked about, as long as the actor lives. The table that is asked with is the data source as Setup writes it, and the table's name: never the values (203).
- **Nothing is thrown inside the hook.** SQLite calls it from its own code. What goes wrong there is kept, and stops the statement when it's back.
- **One reading of a column.** A select reads a value from the statement (`statement/column`), the hook hands over another thing to read from. The kinds of column are the same ones, so a `bool`, a date and a `real` are read in one place, whichever it comes from.
- **The old rows are the table's to give.** A table keeps a row as its values alone, so something put on a row is gone when the row is in a table (123).
- **A step is one event,** also when it inserts a list and so runs a statement for each row. An `upsert` tells of new rows as inserted and of changed ones as updated.
- **A `before` event's goal holds no connection and no turn to write** while it runs: it may write to the same database itself. One that is cancelled (`on.cancel`) cancels the step, as before any action.
- **What a statement touches is known from its preparing** (`allow/act`), the rows that go with others too. It's never read from the step's words, nor from the `.pr`.
- **An event that comes of a step is on the step's data source** (`source/list/this.cs`, `Event`): that is there already, and a second way to it isn't needed.
- **The data sources have a list** (`source/list/this.cs`), and what asks for one by its name asks that list.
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

## The second run, after v41

The events are built (v41, c9a4a33c1) and its choices stand. What is left of the coder's part:

- **208, and only that:** the door looks for the module's node before its actions, as point 1 says now. v41 built it after them. The test that walks every action by its dotted name, the two tests on `%!db["source"].on.start%` and `%!db.source.on.start%`, and the five that waited.
- `./dev.sh full` again on the last commit.

**For security, besides point 9:** v41 reads from the code, and didn't run, that `insert or replace` in the goal of a `before delete` event on the same table is stopped. Run it.

**For docs, besides point 11:** two changes to one row in one step are two rows in the event, and `after select` on a step that copies rows is handed the step's own answer.

## The third run, after security v19

The line stopped after five rounds. Codeanalyzer v42 passed; `.bot/db-stage1/security/v19/result.md` is open. Coder:

- **23 (high), decision 211:** a row SQLite takes away to make room, on a table with a `before update` on it or on a column, stops the step as for `before delete`, and the error says `insert or update`. A real `delete` isn't stopped, nor `insert or replace` of a new row. Test the shape security names: a table whose key to itself cascades.
- **24:** `set rowid =` is the column `id` to an event.
- **25:** fix it only if it's a few lines (the text's bytes compared); else say so in the report.
- Take `origin/runtime2` in, and `./dev.sh full` on the last commit.

The builder isn't in this run. **Tester:** point 10 as written; you haven't run on the events yet. **Docs:** also that `insert or replace` starts no `after update`; the row is told of as inserted.
