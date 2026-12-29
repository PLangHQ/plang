# Brief for run 2 (a draft until run 1 is read)

Run 2 builds `Setup`, the data sources, `create`, `insert`, and `select` with lazy rows. The plan is `start.md`; this says only what is easy to miss.

## Coder

**Speed, overhead and memory are part of the work, not something for later** (Ingi: "Fast fast fast"; `start.md`, "Fast"). Begin with these, since the rest stands on them:

1. **Measure first.** The part `db` in `Tools/Bench/run.sh`, each number beside SQLite alone. Take the first row with statements prepared each time, as run 1 left it, so that what follows can be seen.
2. **Keep the prepared statements,** by SQL and by the action's list. Each has its own list in force when it's prepared, when it runs and before every read. Reset it and clear its parameters when it has run.
3. **Rows that share their columns.** Inside `dict`, with no new member for others. If it needs one, ask me before you build it. The csv reader makes its rows the same way.
   - A `where` on a table of 20,000 rows allocates 57 MB, close to 3 KB a row (your own table, run 1, round 3). My guess, from reading: a csv's row lies there as a C# `Dictionary`, and each read of it makes a new `dict`, with names and positions of its own (`type/item/dict/this.cs`, the constructor over a `Dictionary`). A row that is a `dict` from the start, sharing its columns, would then cost neither. Measure `where` before and after too.
4. In your summary: each number before and after, what plang adds to SQLite alone, and where most of it goes. Also what you chose not to make faster, and why.

Then:

- An open answer reads through `list` in the way you describe in your summary of run 1. I say yes or no to that here when run 1 is read.
- **Before any action runs:** a connection that is disposed twice, after somebody else has taken it, is held by two (the codeanalyzer and security, run 1). One of them can then run a statement under the other's list. Security's way: what `Take` hands out is a thing of its own each time, and is dead once it's disposed. A check in the pool isn't enough. A test seen red first.
- A step's time limit and a cancel stop a statement that is running (`start.md`; security, run 1). Nothing does today.
- The table that says which setup steps have run is refused by its name, whatever the column, also when SQLite names none (`select count(*)`).
- What a step sends to the database as a value asks `View.Send`.
- `main` and `temp` are refused as names of a data source.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- `test/app/setupgoal` goes.

## Codeanalyzer

Run the bench's part `db` and compare it with the row before it. Follow each row and each value from SQLite to the variable: what is made twice, copied, walked or kept without being asked for is a finding.

## Security

A statement is kept now. Try to get one to run under another action's list, to give a value from the run before, and to hold an old view of the database.
