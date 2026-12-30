# v31: run 9, the build knows the data sources

From `architect/plan/brief-run-9.md`; its numbers are used here. No baseline run: HEAD's production code is v30's, whose gate is in
`../v30/gate-tests.md` (Modules 21 red by name, 18 of them the stubs of this run; every other suite green).

## Shape

- **The build's list is the run's, with other members** (pattern: a type per kind, decided at birth; one concept, one birth
  method). `source.list.@this` keeps the names, the finding and every refusal. `source/list/build/this.cs` derives from it: its
  members are what the steps of one `Setup` say, where the run's come from the store. `build.setup` holds one for each `Setup`, made
  by the first that asks. `source/this.Build.cs` keeps what one data source answers for itself: the steps that make it.
- **`create data source` is read in one place** (`Said`), which throws each refusal. The run then looks at the file and keeps it, the
  build does neither. A name with a variable and a path is refused there (178).
- **An action asks through the list there is**: `source.list.Build(action)` answers the build's list for the action's goal, null
  outside a build. `ISql`, `db.source`, `db.set` and `db.remove` hand themselves to it. A step does too, for what no action of it can
  say: a step in a setup goal with no db action, and the variables it reads.
- **Which data source a step is on** (181): the one it names; else the `set` that has surely run, found by one walk over the goal's
  code as it nests (a branch, a loop's turn, a recovery, what is bound for later); else any. The run answers the same question from
  its frames, which the build hasn't got.
- **Order** (4): `build.goals` answers its list before `Setup` is built, so a new `create data source` has no code then. A goal that a
  step of `Setup` names in its words comes right after `Setup`, in the order they are named there. That only orders: which goal is a
  setup goal is asked of the code.
- **A data source with no setup goal** (9): the tables its SQL names are made up on an empty database, so that all else is still
  asked of SQLite.

## Order of work

A (1 to 13), then C (16 to 22), B, D. Tests first in each, seen red.
