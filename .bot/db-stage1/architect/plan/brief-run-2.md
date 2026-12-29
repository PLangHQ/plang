# Brief for run 2 (a draft until run 1 is read)

Run 2 builds `Setup`, the data sources, `create`, `insert`, and `select` with lazy rows. The plan is `start.md`; this says only what is easy to miss.

## Coder

**Speed, overhead and memory are part of the work, not something for later** (Ingi: "Fast fast fast"; `start.md`, "Fast"). Begin with these, since the rest stands on them:

1. **Measure first.** The part `db` in `Tools/Bench/run.sh`, each number beside SQLite alone. Take the first row with statements prepared each time, as run 1 left it, so that what follows can be seen.
2. **Keep the prepared statements,** by SQL and by the action's list. Each has its own list in force when it's prepared, when it runs and before every read. Reset it and clear its parameters when it has run.
3. **Rows that share their columns.** Inside `dict`, with no new member for others. If it needs one, ask me before you build it. The csv reader makes its rows the same way.
4. In your summary: each number before and after, what plang adds to SQLite alone, and where most of it goes. Also what you chose not to make faster, and why.

Then:

- An open answer reads through `list` in the way you describe in your summary of run 1. I say yes or no to that here when run 1 is read.
- A connection that is disposed twice, after somebody else has taken it, is held by two (the codeanalyzer, run 1). The pool is shared for the first time in this run, so it's fixed here, with a test seen red first.
- `main` and `temp` are refused as names of a data source.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- `test/app/setupgoal` goes.

## Codeanalyzer

Run the bench's part `db` and compare it with the row before it. Follow each row and each value from SQLite to the variable: what is made twice, copied, walked or kept without being asked for is a finding.

## Security

A statement is kept now. Try to get one to run under another action's list, to give a value from the run before, and to hold an old view of the database.
