# security v16: run 9 (dfc1e5172)

**Verdict: pass. No critical, high or medium. One new low one.**

## The change since v15

`build/setup/this.cs` `Top`: the build now looks for a setup goal among each file's own goals only, as the run does. It
narrows what a build takes. Nothing new is opened or asked. The tests change no production code; no assert on a refusal is
loosened that I saw (the two clock tests now wait for each other).

## 19, low (pattern: one question, one answer). The build takes a `..` setup goal the run refuses

`create data source shop, setup goal x/../ShopTables` builds with no word. The run's `goal.list.Find(name, caller)` refuses
any name with `..` (`GoalNameClimbs`, `goal/list/this.cs`), but the overload the build asks, `Find(name, caller, among)`,
has no such line and `Place` folds the `..` away. So the program builds and then doesn't start.

- Probed: `x/../ShopTables` builds; `../ShopTables` and `/../../ShopTables` are refused at the root.
- By reading, not probed: from a Setup in a subfolder, `../X` can also match a goal of this build one folder up.
- No security effect: the among-list holds only goals this build builds, and the run refuses. Older than v33 (c864e310e).
- **My v15 was wrong on this:** it said a setup goal with `..` is refused. It is only where the fallback lookup is reached.
- Fix, if taken up: the `..` refusal in one place both `Find`s ask. With 18, for the backlog; not worth a round.

## Carried

17 and 18 (left for the backlog by coder v33), 2, 6, 7, 8, 9, 12, 13, 14.

## Checks

`BuildSourceTests`: 67, 0 failed. Semgrep: 28 findings, none under `module/build` or `module/db`. The probe is removed. No
full run: the coder's on 9eab2335b is the gate. Not run: `DatabaseOpenTests`, Windows, mutations (the tester's).
