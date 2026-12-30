# webserver stage 1, codeanalyzer v1

**Verdict: FAIL**
**Next bot: coder** (two fixes in C#; nothing for the builder)

Read at `8d4dcb7cd`, diff from `3ef39a7a2`. The new module files, the teaching and `goal/list/this.cs`'s `Find` and `Load` read whole. Probes were throwaway C# tests, deleted; nothing of them is committed.

## Findings, by pattern

### 1. The first asker loads it: a held goal whose `.pr` is gone hides a built one (blocking, this branch)

`PLang/app/goal/list/this.cs:228-231`. `Find` picks a held goal by name and returns its `Load` failure at once. When that goal's `.pr` is gone, the call is `GoalNotBuilt` from then on, also when a built goal of the name is on disk or further along the places. The stale row is never dropped, so it lasts as long as the app.

Probed:

| Case | Held app | Fresh app |
|---|---|---|
| goal `Called` moved from `Tools.goal` to `Called.goal`, rebuilt | `GoalNotBuilt: Goal /Tools.goal isn't built` | finds `/Called.goal` |
| the app's copy of `/system/webserver/RequireSignature.goal` removed | `GoalNotBuilt` | finds the os's |

The second one: an app that drops its own copy of a system goal gets an error on every `require signature` event until restart (it fails closed). Before this branch the old goal ran, which was wrong too; now nothing runs. The plan says a goal file that changes is picked up while the server runs.

Fix at the producer: the list lets go of a held goal whose `.pr` is gone, so `Find` goes on to the other places and the disk. (Skipping only `GoalNotBuilt` inside `Find`'s loop also works, but leaves the stale row for every other reader.) Keep refusing what must be refused: deleted with no replacement still errors, and a parse error or a refused read is still handed back. Test both rows above, seen red.

### 2. One concept, one type: `route.static` reads `%name%`, `route.add` and `route.remove` keep it (this branch)

`PLang/app/module/route/static.cs:13` has `Path` as `list<text>`; `add.cs:13` and `remove.cs:9` have `route.address`. Probed: `route.static(Path=["/img/%id%/**"])` answers `VariableNotFound` for `id`; `route.add` with the same address asks for nothing. With the variable set, static fills it in, and `route.remove` can't name that address the same way.

So "an address can't come from a variable" (doubt 5) is true of two actions of three. Either static's `Path` holds addresses too, or the difference is written down as meant. `goal/step/action/this.cs:521` skips only an option whose own type is a name, so a `list<route.address>` needs its own test (not tried).

### 3. Names in the touched file (small)

- `goal/list/this.cs:221`: `var goal = leaf[(cut + 1)..]` is a string. The new loop then reads `Goal(goal, …) is not { } held`. Creative names `held` (228, new) and `there` (231). Name the string for what it is (a name), and the goal `goal`.
- `goal/list/this.cs:376`: `path.ToString().Replace('\\','/').Contains("/.")` opens the path's box (older, not this branch). The answer is the path's, which is a locked-core member: one line for the backlog, not a fix here.

## The doubt 2 fix: what it asks the disk

One stat of the `.pr` for each call of a held goal and no read, pinned by `LoaderAsksTests.AHeldGoalCalledByItsName_AsksOneStatAndReadsNothing`. That is what a load of a held goal already asked, so it is within the brief's rule. No member added. The caller's own chain (`near`, line 212) asks nothing, so a goal in the caller's own file is the running one's. A goal inherited by a sub app still reaches its maker through `caller.App`, probed: the change is seen.

The cost is on a per-row path: `foreach` only calls goals, so 1,000 rows are 1,000 stats. The two numbers on record disagree: `result.md` says the load is 7.1 KB of a find's 9.4 KB, `BirthTests.cs:355` went from 1,152 to 2,864 bytes per find (+1.7 KB). The coder should say which is one call's cost; it is what the architect is asked to accept.

## Do the doubts' answers follow from what was run?

| Doubt | Follows? | |
|---|---|---|
| 1 | yes | run with `before goal`, not a request's moment; the report says so |
| 3 | yes, for what was seen | that the server must put itself on each request's app is a design conclusion, not a run |
| 4 | the conclusion holds, one run shows less than it reads as | `set %!user.identity% = "evil"` makes a plain dict variable `!user` (probed: type `dict`, `{identity: evil}`). No actor is involved. What carries the conclusion is the `name` member test |
| 6 | yes | `stop webserver` arriving as a cancel is inferred; Ctrl+C and SIGTERM were sent |
| 7 | yes, for the mechanism | through `before goal`; no test names `RequireSignature`, so deleting it turns nothing red until stage 2 or 3 tests it |

## The new actions and teaching

Each action is in the module its words belong to. Option names follow precedent (`OnStart`, `Goal`). The builder's teaching reads consistently, its examples share variable names across actions, and no `.pr` or plang source was changed by it beyond the reports' account. No finding in the teaching; nothing for the builder to redo.

Not blocking, for the stage that builds them:

- `response/set.cs`: `Expires` with no `Cookie` is accepted, and would be silently dropped. A `Validate`, or the coder's split into `response.cookie`.
- `webserver/require.cs:19`: `Signature=%flag%` that is false at run lets the request through. Stage 3, and security's.

## OBP

Shape smells over the diff: glued name no (`OnStart` is precedent), creative name **yes** (finding 3), naked collection no, middleman no, cross-file lock no, stored twice no, split lifecycle **yes** (finding 1: the row is added by `Load` and never let go), flat copy no, raw hand-off no, stray helper no, broken seal no, opened box **yes, older** (finding 3), clr leak no, late stamp no, envelope no, fork **yes** (finding 2), eager placement no, second answer no, verb+noun no.

`Tools/ObpScan` was not run: the new files are short and were read whole, and it takes a type name I didn't chase for the list.

## Locked core

Members added to the core that aren't private or overrides: **none**. The new actions and types in `surface_golden.txt` are the ones decision 69 orders.

For the architect to know: `route.address` implements the core's `IName` (the doc on `IName.cs` changed from "only variable" to two). No member, but it is a second kind of name, and everything keyed on `IsName` now applies to it (`action/this.cs:521`, `this.Schema.cs:50`, `type/this.cs:485`, `data/this.cs:574,816`, the generator).

## Bench

`birth` and `request` only, planghost i5-11300H, load up to 57.8: times are not readable, bytes are.

| | this | last full row here (`kept-values`, ac79da017) |
|---|---|---|
| sub birth | 35 KB | 41 KB |
| root birth | 2,042 KB | 2,177 KB |
| sub request | 192 KB | 206 KB |
| root request | 3,130 KB | 3,597 KB |
| held MB | flat at 2.0 | flat at 2.1 |

Nothing grew. The request app's goal calls no other goal, so the bench does not see finding 1's per-call cost.

## The builder's report

Read; nothing to send back. Three of its points are the architect's: the refusal at `event/on/this.cs:154` whose fixed example led the writer to bind before every step (older C#, worth a fix), no database module for `LoadUser`, and `%!user%` steps to be measured again when the shortcut exists.

Not re-run here: the full suite (the coder's and builder's gate) and the live measurements.
