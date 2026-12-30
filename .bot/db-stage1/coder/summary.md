# db-stage1, coder: v33 (run 9: the build and the data sources, and what run 8 left; the tester's round 2)

Code: c864e310e, 7724b6c6f and 9eab2335b. The gate: `v33/gate-tests.md`. The brief: `../architect/plan/brief-run-9.md`. Runs 1 to 8 are in this file's history and
in `v1` to `v30`. The builder isn't in this run; what it needs is in `builder-handoff.md`.

## After the tester (v33)

The tester (v32) found no fault in the code, and eight things no test guarded. All have a test now, each seen red with its line broken.

- **The one that couldn't fail:** what a step on two data sources touches. The first one had the whole answer alone. Now each has a table that
  only its own delete reaches.
- **New:** a create of `Setup` on another data source, `Setup` as a setup goal, a data source name too long to be shown, an `if` with a db
  step under it in a setup goal, a variable the same step wrote, a column named `plang_none`, and the count of the open databases (two of one
  name, one let go twice, what is left to close from before).
- **Two older tests hung on the clock** and were red under load. They wait for each other now (`Program.Meet`): 24 of 24 green, 8 at once.
- **One line of the code changed,** the codeanalyzer's carried one: a setup goal is a file's own goal, as in the run. One that stands under
  another file's goal was found by the build alone, and the run would have stopped. `build/setup/this.cs`, `Top`.
- **For the backlog, not done:** security's 17 (a new id that is taken, under `insert or ignore` or a false `where`) and 18 (the build takes a
  path the run refuses).

## After the codeanalyzer (v32)

The codeanalyzer (v31) found that a goal named like a table was built before the setup goal it needs, so a first build stopped. The order
was guessed from the words of `Setup`'s steps, since its code isn't there when the goals are listed.

- **Before:** `build.goals` answered a list in a fixed order, sorted by those words.
- **Now:** it answers the build's own list, `build/goal/list/this.cs`, which says its order each time it is asked: the Setups, then the goals
  their data sources name in their code, then the rest. The builder's loop gets to the second part once Setup is built, so `Build.goal`
  is as it was. It holds with a saved Setup too, when only some files are built. I also ran `plang build` itself on a small app with a
  goal `Users`: right at the first build.
- **Limit:** a Setup whose `create data source` step couldn't be built names no goal, so its setup goal is then built where it was found.
- **The four small ones** are done: `step.Always` is the step's; `Bound`, `IsThere` for the double names; one list is kept for a goal with no
  Setup; and `The data source shop is made twice: one step makes it.` The build is the one that is right there (`start.md`, 18b, decision 47).
- **Left as the review says:** what has surely run before an action (`Set`, `Walk`, `Held`) stays in the data sources' list.
- **For the architect:** a `create data source` step that is changed is a new step in the run (`start.md`, 133), but the build's warning
  `SetupChanged` says to write what is to change as a new step, and a second one for the same data source is refused. For that one
  action the warning's advice is wrong. I left it.

## What the developer sees

```plang
Setup
- create data source shop, setup goal ShopTables

Start
- set data source shop
- select name from users
```

The build stops at the last step: the SQL `doesn't fit the data source shop, which the step is on. It fits data` (`DataSourceUnfit`).
Without the `set`, the step may be on any, and is fine when it fits one. When it fits two the build warns, and names both
(`DataSourceUnsaid`).

## A. The build knows the data sources (points 1 to 13)

- **One list, two askers.** `db/source/list/build/this.cs` is new, and is a `source/list`: what a `create data source` says, the names, and
  the refusals are the base's (`Said`, `Twice`, `Find`, `Written`), so a run and a build refuse by the same lines. The build's makes each
  database in memory (`IDatabase.Schema`) from the steps of its setup goal. No file is opened, and nobody is asked.
- **Which one a step is on** is answered in one place there, `Look`: the one the step says, the one its setup goal is for, the last `set`
  that has surely run (`Set`), else any. A `set` under an `if`, in a loop, in a recovery or whose error is taken isn't sure.
- **A name with a variable takes no path** (security 15), in the run too: `DataSourceNameRefused`.
- **New keys:** `DataSourceUnfit`, `DataSourceUnsaid` and `DataSourceUnchecked` (warnings), `SetupStepRefused`, `SetupVariable`,
  `LikeVariable`, `JoinRefused`. The others are the run's.
- **What it costs** (planghost, Debug, a test that builds the app without the llm): 30 tables and 100 db steps in ten goals took 750 to
  1,000 ms with `data` alone, before and now. With 5 data sources it is the same. A second build, with all saved, went from about 130 to 140 ms.
- **An older bug, found on the way:** a step the build had refused once was never judged by `Validate` when the writer answered again, so
  a second wrong answer could pass. `goal/step/this.Judge.cs` clears the first refusal now.

## B and C (points 14 to 22)

- **`like '%apple%'`** (14) stops before the llm is asked. A saved step with it is opened again.
- **A join with `using (…)` or `natural`** (15) is refused in the build, in a view too. `sqlite/sql/this.cs`, `Join`.
- **An upsert whose new id is another's** (17) stops with `ValueExists` and changes nothing. SQLite's own word on each changed row
  (`sqlite3_update_hook`) says whether a row was changed or added. I left out `last_insert_rowid()`: in a table with `id int primary key`
  it is another number for every new row, and every upsert that adds one would have stopped. An upsert of one row runs in a transaction for
  this: **4 to 5 µs more** (Release, a file), and 0.25 µs for listening.
- **A row's id** (18): the time and one number of 22 bits.
- **The open databases** (19): `sqlite/list/this.cs`. How many are open is kept, and one look finds the 64 that go next.
- **Small** (16, 20, 21, 22): done, 16, 21 and 22 each with its test. `IsComposite` is gone from `setting`, no member others see is new.

## D (points 23 to 28)

24 (`action.Every`), 25, 26, 27 and 28 are done.

**23 is half done, and the rest needs a yes.** The flag is gone, and `%goal.IsCached%` opens the steps that no longer hold each time it is
asked. The C# property stays beside it. Making it one awaited member takes `.isCached : bool` off the pinned surface (`goal`,
`goal.pattern`, `parent.goal`), and no decision covers that. I built it, saw the surface golden go red, and took it back. With a yes it is
some 20 lines.

## Settled here, smaller than a question

- **In a setup goal** a step may read what plang has itself (`%Now%`, `%!…%`) and what an action before it in the same step wrote. Any other
  variable is refused, but for the ones in the data source's name.
- **A step of `Setup` on another data source** is checked once that one's setup goal is built. Before that it is warned of, as unchecked.
- **A saved step whose `.pr` says nothing it touches, and that touches a table now,** is built again.
- **A saved step is judged again where its goal is walked,** since a `set` written above it may have moved it (`step.list`, `Kept`).
  `BuiltGoalWalkTests` therefore sees five old `.pr` files frozen with an option that is gone (`on.event`'s `scope`, `permission.give`'s
  `run`). A build opens such a step itself. The test names the five, and any other is red. The builder can build them in run 10.
- **A table `without rowid`,** which a step of Setup can make and a file made elsewhere may have: SQLite tells nothing of its rows, so an
  upsert there by a taken new id isn't seen, and changes that row.
- **An upsert that writes a new id onto the row it finds** (`set id=excluded.id`) stops with `ValueExists` too.

## Code example

```csharp
// connection/this.cs: the row that was there has the id plang gave a new one
if (snowflake is { } number && write.IsSeeking && _handle.IsFound(this) && $"{result[^1]}" == $"{number}")
    throw new AppException(new fault.@this(SQLITE_CONSTRAINT_PRIMARYKEY, null).Error);   // undone in its transaction
```

## Tests

`BuildCheckTests` (the 18 stubs) and `BuildSourceTests` (new) for A; `BuildStepTests`, `RowWriteTests`, `RowIdTests`, `DatabaseOpenTests`,
`DatabaseFileTests`, `DatabaseRemoveTests`, `BuildDatabaseTests` for the rest. 33 guards were taken out one at a time, and each turned a
test red. Four didn't at first (a `set` that takes an earlier one away, in three places, and the saved `like`): their tests are new.

## For the reviewers

- **Codeanalyzer:** the bench wasn't run. An upsert, and opening one more with 10,000 open, are yours to measure.
- **Security:** the `without rowid` table above.
- Windows: nothing was run there.

## What's left

- Run 10: the words the llm is taught, the plang tests, the 8 stale ones, the five old `.pr` files above.
- Point 23: a yes to the surface change, or leave it as it is.
- Stage 3: the 2 stubs in `SelectReadingTests`.
