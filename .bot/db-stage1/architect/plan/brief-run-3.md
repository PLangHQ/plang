# Run 3 of stage 1: a draft, finished when run 2 is read

`Setup`, data sources, `create`, `insert` and `select`, on top of what run 2 built.

What is known already and must not be forgotten:

- An action has `Source`, and the data source has the provider (96).
- `main` and `temp` are refused as names of a data source.
- The table that says which setup steps have run is refused by its name, whatever the column, also when SQLite names none (`select count(*)`; security, run 1).
- What a step sends to the database as a value asks `View.Send`.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- `test/app/setupgoal` goes.
- An open answer lies on its goal's frame and the run's connection on the run's outermost one, and a frame disposes what lies on it when it ends (90).
- The bench's part `db` gets the same numbers through a step, beside the ones from run 2, so what an action adds is seen.
- The plang tests are built here, so the builder is in the chain.
