# codeanalyzer v33: run 9, round 3 (coder v33)

Read at HEAD `0a9c47596` (code `9eab2335b`). Diff `bfdca5d9f..HEAD`: `build/setup/this.cs`, `build/goal/list/this.cs`,
five db test files.

**Verdict: PASS. Next bot: tester.** v32's two small ones are fixed. One name is left, not worth a round.

## By pattern

**One question, one answer (v32's finding 1): fixed.** `build/setup/this.cs` `Top` gives the lookup only each file's own
goal. That is what the run's `goal.list.Find` looks among (`Chain(caller)` first, then the folder's top goals), so the
brief's example with `UserTables` under `Setup` in one file is still found, through the caller's chain.
`AGoalUnderAnotherFilesOwn_IsNoSetupGoal` guards `Find`.

- Deletion test, by reading: with `_goal.Values` back in `Named` alone, no test goes red. There the answer only orders the
  files' own goals. `Top` still belongs there, so that both lookups have the same candidates.
- `In` now asks `Top` too: the same answer as before.

**Names (v32's finding 2): fixed** (`_setups`, `setup`). One left: `build/setup/this.cs` `Order`, `all` holds the Setups;
`setups` says it.

## Passes

- **OBP:** no shape smell in the diff. Locked core not touched. No added member others see (`Top` is private).
- **Simplification, readability, behaviour:** nothing more. No new catch, cast or throw.
- **Tests:** `DatabaseOpenTests` 30, `BuildSourceTests` 67, `DataSourceStackTests` 41, all green (planghost, one run).
  The two that waited on the clock now wait for each other (`Program.Meet`).
- **Mutation:** one expected value in `WhenAllAreInUse_…` made wrong: red in 1.6 s, no hang, although its sleeps are then
  never released. Reverted, tree clean.
- **Bench:** not run. The diff is a filter on the build's candidates and two names; no part of `run.sh` measures it.
- **Gate:** not run again. `coder/v33/gate-tests.md` on `9eab2335b`: 3 reds, all old.

## Still with the architect (from v31 and v32, and security v15)

- Point 23's surface yes (`.isCached`).
- Request bytes grown earlier on the branch, outside the band (v31, Bench).
- `SetupChanged`'s advice is wrong for a changed `create data source` step (coder v32).
- Security 17 and 18, left for the backlog by coder v33.
