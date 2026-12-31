# db-stage1, coder: v34 (run 10: one `IsCached`, a build that refuses what the run refuses, and the last plang tests)

Code: 3d390114f and e789758fd. The gate: `v34/gate-tests.md`. The brief: `../architect/plan/brief-run-10.md`, points 1 to 6. Points 7 to 17 are the
builder's, and what it needs is in `builder-handoff.md`. Runs 1 to 9 are in this file's history and in `v1` to `v33`.

## What the developer sees

```plang
Setup
- create data source shop, setup goal x/../ShopTables
```

The build stops now, with the words the start stopped with: `'x/../ShopTables' climbs out of its folder ('..'): …`. Before, it built and
the program didn't start. When a `create data source` that was built is changed, the build no longer says to write a new step.

## What was done

1. **`goal.IsCached` is one awaited member** (183): `[LlmBuilder] Task<bool> IsCached(context)` in `goal/this.cs`. It opens the saved steps
   that no longer hold, here and in the goals under it, then answers. The property, `Reopen` and the read by name in `this.Item.cs` are gone.
   A type's member may already be a method that asks only for its asker, and plang awaits it, so nothing new was needed.
   **The surface golden did not move, so it isn't pinned again:** plang still sees `isCached : bool`, and C#'s side of a goal isn't in it.
2. **What the run refuses in a `create data source`, the build refuses** (186). `Said` in `source/list`, which both ask, asks the kind of
   database `Refused(source)`: a path in an app's stores, one that is no file, a name too long for a folder. No database is opened. `..` in
   a setup goal's name is one fact, `Climbs` in `goal/list`, which both `Find`s ask.
3. **`SetupChanged` for a `create data source`.** What is so, each with a test in `DataSourceSetupTests`: from the next start the data source
   is as the step says, and the database it had stays where it is, rows and all. With another setup goal, that one runs on the database that is
   there. A step taken out, or with another name, leaves the data source it made. The warning says so.
4. **A request app's bytes:** `v34/bytes.md`. An app born in a server for one request hasn't grown (208 to 210 KB); the `sub` in the brief is
   a root app's birth. A root's birth grew by 67 KB of 2,244: four types and three actions more, in lists every root app makes whole at birth.
   Nothing of a database is made there, so there was nothing to load later, and no code was changed.
   A root app's whole request grew by 85 KB of 3,738, and the 18 KB that aren't its birth I did not find in the hour.
5. **The plang tests:** `StartsAndEnds` (9b), `NotInWords` (9c), `LikeIsSqls` (9d) and `CapitalsOfAnyLanguage` (9e) in `select/`, and
   `ItAsksFirst` (13b) in `remove/`, each with its line in `start.goal`. I ran the steps of all five through a real build and start, with the
   code the builder should write given by hand, in a C# test I then took out: all hold.
6. `all` in `Order` is `setups`.

## Example

```csharp
// before: C# asked a property, plang asked it by name after `Reopen`
// now, both:
if (await goal.IsCached(context)) …
```

## Settled here, smaller than a question

- **What the build does not refuse:** a path outside the app, which hangs on a permission, and one that differs from a file that is there in
  capitals alone. Both hang on the machine the program runs on, so they stay the run's.
- **A setup goal that is there but can't be used** (`GoalNotBuilt`, `GoalNameClimbs`) is said with its own error, no longer as `isn't there`.
- **`IDatabase` has one member more,** `Refused(source)`. It is the db module's own interface, not the locked core.

## For the architect

- **`goal.IsCached` is a read with an effect,** as 183 says. `NavigableFactsTests` holds that a member plang reads by a call has none, so it is
  named there with why: only a goal being built has saved steps, and in a program that runs it changes nothing.
- **A signing test was red once,** `TheNonce_IsRememberedForTheWindow`, and I did not find why (`v34/gate-tests.md`).
- **A data source whose step is taken out is still there in the run, and the build doesn't know it.** A step that names it runs, but is refused
  when it is built. By reading, not run: when a step is given another name and keeps its path, the start stops with `DataSourceTwice`, since
  the old one still has that file, and nothing in plang takes a data source away. For the backlog, I think.
- **The type list at a root app's birth** (`v34/bytes.md`, the end): every new type costs every root app some 15 KB.

## Next

The builder: the words, the plang tests' `.pr` files, the five old ones. Then the codeanalyzer.
