# cleanup review, `a7c3f11fd..089d5443f`

**Verdict: NEEDS WORK, small. No product bug found, nothing blocking.**

## Findings

By pattern. 1 to 3 are tests to add, 4 is a one-line C# fix.

1. **Deletion test: a hit ends the beginning.** `goal/step/action/attempt/this.cs:33` (`if (result.Handled) return result;`). Removed: 264 clause tests stay green. Nothing shows that a clause inside a cache that hits never begins. A test that would (not tried): a cache held with one `Key`, the action's own with another, and the second key is not written on a hit.
2. **Deletion test: a retry is another attempt.** `goal/step/action/this.cs:253-254` (the fresh `attempt` on the frame). Removed: 264 stay green. The first try's handlers then begin again beside the new ones, on every retry. A test that would (not tried): `on.error(Order=GoalFirst, RetryCount=1)` with a recovery that changes `%n%`, under a held `on.cache(Key="k-%n%")`: only the retry's key is stored by the retry.
3. **Deletion test: a cut in `Begin` that no clause answers.** `attempt/this.cs:40` (`_cut = …Capture(ex)`). Removed: 264 stay green, `ACutWhileACacheBegins…` included, because the outer deadline answers that cut anyway. By reading: without the line, a caller's cancellation that lands while a clause begins becomes an ordinary failure that `on.error` can take. A test: that cut under `on.error(Ignore=true)` still goes up.
4. **Pattern 5, a birth fact and not a search.** `clause/this.cs:38` walks `module.ActionNames` and looks each action up again by name (`module[action]!`). `module.Actions` already holds them (private, `module/this.cs:271`): make it internal and ask `Modules.SelectMany(m => m.Actions).Any(item.Has)`.

## The question on `item.Has`

- Only at the bind: `clause.Event`'s one caller is `on.event`'s `Start` (`module/on/event.cs:79`). So once per run of that step, never per action run.
- It builds nothing: catalog actions are made when their module registers (`module/this.cs:244-261`). Probed: after a refusal (the walk through all 140), only two options lists and two resolvers exist, `on.event`'s and `on.timeout`'s own.
- Cost: it stops at the first action the item has; a refusal walks all, 0.17 to 0.75 ms and about 10 KB.

## Mutations (each reverted)

| Removed or turned | Red |
|---|---|
| begin order | 3 (none at 56da136ec) |
| end order | 1 |
| hit returns early | **0** |
| fresh attempt on retry | **0** |
| a cut rethrown after the ends | 1 |
| a cut dropped when an outer deadline answers | 1 |
| a cut kept in `Begin` | **0** |
| a certain clause settles no module | 3 |
| the main module exempt from the share bars | 1 |

Decision 16 checked: with the refusal taken out, a clause held on `type.goal.on.error`, `type.step.on.error` or `type.goal.on.start` still doesn't run. It was bound and never ran.

## Parts 3 and 4

Every test that left went with a member that left. `AComputedOption_IsWorkedOutOnce` went with `DynamicData`; the same claim stands on a counted member (`EachOption…`, `Counted`). The surface golden loses only the approved names. Nothing in production code still names a removed member. Docs were fixed by 89905c85c; `PLang.Tests/Shared/GlobalUsings.cs.txt:37` still names `DynamicData` (a dead text file).

## Bench

Load 11 to 18 on 8 cores, so times are not comparable. Bytes, against the `no-reflection` row (84c0d9a5d, in the parent):

| | before | now |
|---|---|---|
| root request | 3,434 KB | 3,435 KB |
| sub request | 209 KB | 203 KB |
| root birth | 2,090 KB | 2,085 KB |
| sub birth | 39 KB | 37 KB |
| held | 2.0 MB | 2.0 MB |

An action with no clause, one `variable.set` step, 100,000 runs: **14,792 bytes against 14,880** on a7c3f11fd.

## Not done

- Files were read by their diffs; read whole: `attempt`, `on/cache`, `on/timeout`, `on/event`, `event/clause`, `action/clause`.
- The full C# and plang runs are the coder's. I didn't run `test/plan/cleanup/`.

## Re-check of 1fce42375: PASS

In a copy of the tree, `HeldClauseAttemptTests` (13, all green), one line removed at a time:

| Finding | Red |
|---|---|
| 1, a hit returns early | `AClauseInsideACacheThatHits_NeverBegins` |
| 2, a fresh attempt on retry | `ARetry_HasNoneOfTheClausesOfTheTryBefore` |
| 3, a cut kept in `Begin` | `ACallersCancellationWhileACacheBegins_GoesOnUp` |

4, by reading: `clause/this.cs:38` asks `module.Actions` (now internal); no lookup by name.

## Finding 4 taken back (architect, 2026-12-30)

It asked for `module.Actions` to be opened from private to internal. That widens a member of the module registry, which
is locked and needs Ingi's yes; the surface golden shows only public and protected members, so it doesn't catch this.
The clause asks by name, as at 089d5443f. Findings 1 to 3 and their tests stand.

## Locked core

One member was widened by my finding 4, `module.Actions` (private to internal, 1fce42375), with no yes from Ingi.
Reverted by 3ea138b94: it is private again.
