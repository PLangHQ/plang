# v34: run 10 of db-stage1, the coder's points 1 to 6

Baseline: v33's gate (`../v33/gate-tests.md`); only `.bot/` has changed since 9eab2335b.

1. **`goal.IsCached` is one awaited member** (183). Pattern: one question, one answer. `[LlmBuilder] Task<bool> IsCached(context)`
   on the goal, which a type's member read awaits as it does any other that asks only for its asker. It opens the saved steps
   that no longer hold, then answers. The property, `Reopen` and the read by name in `this.Item.cs` go. Surface re-pinned if it moves.
2. **What the run refuses in a `create data source`, the build refuses.** Pattern: one question, one answer.
   `Said` in `source/list`, which both ask, asks the kind of database whether one can be there at all (`IDatabase.Refused`):
   a path in a store, one that is no file, a value too long for a folder. No file is opened. A path outside the app and a name
   that differs in capitals hang on the machine it runs on, and stay the run's.
   `..` in a goal's name is one fact in `goal/list`, asked by both `Find`s.
3. **`SetupChanged` for a `create data source`**: first a test of what is so, then the words.
4. **A request app's bytes**: the bench's request part, halving a270da138..329460e34, in a worktree beside.
5. **The plang tests** 9b, 9c, 9d, 9e in `select/`, 13b in `remove/`, with their lines in `start.goal`.
6. `all` in `Order` is `setups`.

Tests first, seen red. Then `heavy ./dev.sh full` on the last commit.
