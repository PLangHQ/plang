# Run 4 of stage 1: a draft, finished while run 3 is built

`Setup`, data sources, `create`, `insert` and `select`, on top of what runs 1 to 3 built.

What is known already and must not be forgotten:

- An action has `Source`, and the data source has the provider (96).
- `main` and `temp` are refused as names of a data source.
- The table that says which setup steps have run is refused by its name, whatever the column, also when SQLite names none (`select count(*)`; security, run 1).
- What a step sends to the database as a value asks `View.Send`.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- `test/app/setupgoal` goes.
- An open answer lies on its goal's frame and the run's connection on the run's outermost one, and a frame disposes what lies on it when it ends (90).
- The bench's part `db` gets the same numbers through a step, beside the ones from C#, so what an action adds is seen.
- The plang tests are built here, so the builder is in the chain.
- No new check of a value's type in C# (105).

From run 2's reviews, to be settled in this brief:

- **A select that is half read shows the next select on its connection the old data** (security, probed: 3 rows where another connection sees 4). A run keeps one connection for each data source, so a later step would read stale rows. Either the open answers are read to their end before another select too, or that select gets a connection of its own.
- **Rows that are read because a connection goes back have no limit in number or time,** and the time limit of the step that made the select no longer holds then (security). A view in a database somebody gave can be endless.
- **A stop between two rows ends the table for good,** so after a later step's `timeout` whoever reads the table on gets `Cancelled` (coder, codeanalyzer). The one who asked should be stopped, and the table go on when it's asked again; only a stop in the middle of SQLite's own step has to end it.
- A connection that goes back rolls back, once a list allows a transaction (security).
- A `-wal`, `-shm` or `-journal` that is a link: refused by us, or SQLite's refusal pinned with a test (security).
- `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary: a proposal, since `list` is locked.
- How many rows a change touched, and the id it made, aren't answered yet; `insert` needs the id.
- The pool has no limit, so nobody waits for a connection yet, and the plan says that whoever waits gives up after a time. The number has to be chosen.
- `synchronous` is SQLite's default (FULL): safest, and slower for writes to a file.
