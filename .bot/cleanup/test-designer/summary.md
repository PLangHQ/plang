# cleanup — test-designer v1

**What this is:** tests for a cache or a timeout held by `on.event` running whole, and for counting in an `if`.
Tests only. Plan: `.bot/cleanup/architect/plan/start.md`.

## Seen red, and why

| Test | Red because |
|---|---|
| `HeldClauseTests` ACache… / ATimeout_IsHeldOnBothSides (before, after) | one event is bound, the side `When` names |
| ATimeoutsDeadline_IsTakenOff… | the fault is there: a before-held deadline is never taken off, the next step ends `Cancelled` |
| UnbindingEitherEvent_LeavesNone, AStepRunTwice… | one event per run, so there is no pair |
| ASubApp_TakesInBothSides | only the before is taken in: nothing is stored |
| AnOnError…(after) | `ClauseNoEvent: on.error runs on no after error` |
| `BoundCacheTests` (both) | bound once now: looks up, never stores |
| `BuiltGoalWalkTests` | 5 `.pr` are stale today, before part 3: `on.event`'s `scope` (test/module/on/event/basic, override), `permission.give`'s `run` (three permission-gate give tests under test/plan) |

**Green, pinning what stays:** the three `ClauseNoEvent` refusals, `on.error` held with `before`, `Sub="none"`, and
the permission gate's event tests (run as guards, unchanged). `%text.grep("x").count%` gives the count today
(probed in C#, probe removed).

## Plang (`test/plan/cleanup/`)

All five written, unbuilt. Tests 1–3 use the plan's "before each …" shape; no wording builds reliably yet
(plang-builder's counts: read 7/10, http 9/10 and 0/10; the sleep one not counted yet).

```
on.event(Event=%!app.module.file.read.on.start%, When=before, Action=on.cache(Duration="10m"))   // both sides
```
