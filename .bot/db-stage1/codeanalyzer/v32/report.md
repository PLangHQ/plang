# codeanalyzer v32: run 9, round 2 (`7724b6c6f`)

Read at HEAD `bfdca5d9f` (only `.bot/` after the code). Diff `35ed1f001..bfdca5d9f`, the touched files.

**Verdict: PASS. Next bot: tester.** v31's fault is fixed, and its four small ones. One small finding was found now, from
`c864e310e` (I missed it in v31). It isn't worth a round.

## v31's findings

1. **Order: fixed.** `build/goal/list/this.cs` says the order when asked, and `loop.foreach` asks lazily
   (`list.EnumerateItems` → `Items` → an iterator), so the setup goals are chosen after Setup is built. One enumerator
   reads it, so no goal is skipped or repeated. The regex over Setup's words is gone. Goals named `Users`, `Orders`,
   `Create`, `Data` are tested.
2. `step.Always` is the step's. 3. `Bound`, `IsThere`, `each.Touch`. 4. One list per goal with no Setup.
5. A data source made twice says so, in the run and the build.

## Carried, small

### 1. One question, one answer: the build finds a setup goal the run doesn't
`PLang/app/module/build/setup/this.cs` (`Named`, `Find`) give `goal.list.Find(name, setup, _goal.Values)` every goal,
sub-goals too (`Add` recurses). The run's lookup takes a sub-goal only from the caller's own file.

Probe (C#, deleted): `setup goal ShopTables`, where `ShopTables` is the second goal of `/Zzz.goal`.
- The build's lookup finds it, so the build judges SQL on its tables.
- The run's `goal.list.Find` answers `goal 'ShopTables' was not found in /` (probed with `Zzz` not loaded; by reading,
  the same when it is).
- The order doesn't move `Zzz.goal` up either (`rest` holds each file's first goal), so by reading, a goal before it that
  uses those tables stops the first build with "isn't built".

So the brief's "found as the run finds it" doesn't hold for this shape. It is rare, and by reading the run stops loudly at
`create data source`, before a row is touched. **Fix:** the candidates are `_goal.Values.Where(goal => goal.Parent == null)`,
at `Find` and `Named`; Setup's own sub-goals are found by the caller's chain already. **Test:** that probe's app stops
the build with `GoalNotFound`.

### 2. Creative names
`build/goal/list/this.cs`: `_build` holds the Setups (`build.setup`), beside `_setup`, the Setup goals: `_setups` says
it. `build/setup/this.cs` `Order`: `its` is the Setup goal.

## Passes

- **OBP:** `build/goal/list` is a program's structure (`list.structure<Goal>`) that answers its own order: the first
  asker loads it. No shape smell beyond the above. `obp-cleanup.md`: not read this round.
- **Behaviour:** a corrupt or old-format saved `setup.pr` with only some files built doesn't stop `build.goals`, which
  now asks `Of` for every goal (probed).
- **Locked core:** not touched. `step.Always` is internal.
- **Deletion test (by reading):** `!setup.Exists(...)` in `Order` changes no answer if removed (`rest.FindIndex` takes a
  goal once); it only saves asking again. Left.
- **Bench:** not run. The diff is the build's order, names and one message; no part of `run.sh` measures them.
- **Gate:** not run again. `coder/v32/gate-tests.md`: no red is new.

## Still with the architect (from v31 and coder v32)

- Point 23's surface yes (`.isCached`).
- Request bytes grown earlier on the branch, outside the band (v31, Bench).
- `SetupChanged`'s advice is wrong for a changed `create data source` step (coder v32).
