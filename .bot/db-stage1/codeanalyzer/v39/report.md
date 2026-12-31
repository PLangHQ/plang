# v39: coder v43 re-reviewed — FAIL, for the coder

Code `80730ae0da`. One finding, a regression the branch brought with events on tables. I missed it in v38. The builder's
part holds (it changed nothing since v38). Behaviour below was run with a throwaway C# test, since removed.

Pattern: one question, one answer, on the element. "Can this path never bind?" is answered by `on.event`'s build from
any hop's error, with one error key excepted by name.

## 1. `on.event`'s build refuses a path with a variable in it (major, a regression)

`PLang/app/module/on/event.cs:51`

```csharp
if (reached is { Success: false, Error: not { Key: "GoalNotBuilt" } }) return reached;
```

A `%variable%` is never set at build, so the hop that holds it errors and the step is refused:
`on.event: Variable %name% is not set, or is not reachable in the current context`.

Refused (run through a whole build, each):

- `%!db.table[%name%].on.insert%`
- `%!db.table["users"].column[%name%].on.update%`
- `%!db.source[%name%].table["users"].on.insert%`
- `%!app.goal[%name%].on.start%`
- `%!app.channel[%name%].on.write%`
- `%!app.module[%name%].on.start%`
- `%!app.variable[%name%].on.set%`

`%!db.table[%name%].on.insert%` binds and runs: with `%name%` = `items`, an insert starts the goal. So the build refuses a
working step. On `origin/runtime2` the same build saves it with `EventUnreached`.

The same line refuses one more thing that the build itself fixes: an event on a goal whose `.pr` is in an old format
(`PrFormatOutdated`, run). The step fails in the build that would rewrite that `.pr`, and passes on the next one. That is
v38's finding 3 again, with another key.

**Root fix:** refuse only what can never bind.

- A hop that holds a variable is not walked: the walk ends there with the warning.
- A goal that isn't usable yet (`GoalNotBuilt`, `PrFormatOutdated`) stays the warning.
- What must still refuse: a literal table, column, data source or moment name that isn't there, and `.on.before`.
  Hops before the variable are still checked, and `Start` still refuses a moment the item takes none of.

**Test:** a whole build of `%!db.table[%name%].on.insert%` and of `%!app.channel[%name%].on.write%` builds, with
`EventUnreached`. Seen red first.

## v38's findings

| v38 | Now |
|---|---|
| 1 a restored event loses its data source | fixed: `[Store] Source` is the name, `Create` refuses a name it can't read |
| 2 moments that never run | fixed: `db.table` and `db.column` are `IRefusing` |
| 3 a goal built later | fixed for `GoalNotBuilt`; the rest of that line is finding 1 |
| 4 no test for the look-again path | fixed: two tests |
| 5 one question, seven places | fixed: `IsOn` |
| 6 1.3 KB per open database | 0.6 to 0.8 KB left (17.4 and 17.6 KB against 16.8), its parts and reason in `coder/v43/result.md` |

## Also run

- A `before delete` guard, with and without a data source named, runs for a delete from a sub app on the same folder.

## Notes, not blocking

- `db/table/this.cs:83-84`: no test fails if the refusal of an unreadable saved source is removed. Only an edited saved
  run reaches it.
- `db.table`'s `Source` is now public, so a program can read `%table.source%`. A module's own type, not the core.

## Bench, planghost (i5-11300H), db part

Rows of the first run are in `record.md`. A second run was loaded mid-run (every time about three times higher), so it
has no row; its bytes agree with the first.

| | before events (v38 A) | v38 B | v43 |
|---|---|---|---|
| Insert, a step | 84.5 us, 38.7 KB | 89.1 / 90.1 us, 38.8 KB | 90.5 us, 38.8 KB (38.7 in run 2) |
| Select one | 37.6 us, 14.8 KB | 38.3 / 39.0 us, 14.8 KB | **45.5 us**, 14.8 KB |
| Loop, 10,000 | 401.3 MB | 401.6 MB | 401.6 MB |
| Request | 209.2 KB | 209.8 KB | 209.8 KB |
| One open database holds | 16.8 KB | 18.1 KB | 17.6 KB (17.4 in run 2) |

- **Select one at 45.5 us is one reading, not confirmed.** The load kept a clean second run from happening. The other
  selects of the same run are level (by data source 34.1 us against 33.5; first row 239.9 against 235.8), its bytes are
  the same, and v43 changes nothing a select with nobody listening runs beyond a null check. Not a finding.
- Insert is level with v38 B, and about 5 us above the one reading before the events. Earlier rows on this machine read
  90 to 93.

## OBP and locked core

The shape smells were run on the files v43 touched: only finding 1's (a case told by a literal key). No addition to a
locked surface.

## Verdict: NEEDS WORK → coder
