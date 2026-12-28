# loop-once — coder

**Version:** v1. Plan: `.bot/loop-once/architect/plan/start.md` (decisions 1–6).

**What this is.** `foreach %orders%, call Ship order=%item%, on error call Noted`: when an order failed and `Noted`
recovered it, `Ship` ran once more after the loop. And a loop inside a recovery ran no items. Now what follows a loop is run
by the loop, once for each item, and by nobody else, however the loop ends.

**What was done**
- `PLang/app/goal/step/action/loop/this.cs`: a loop holds the actions it runs (`Body`), taken from its list when that is read.
- `PLang/app/goal/step/action/list/this.cs`: `Start` steps over an action's `Body` whatever the action answered, and runs
  the `write to`s at the end itself, so they keep the loop's answer, or its recovery's. `Body(loop)` says which actions are
  the loop's; it replaces `After(action)`. The overload of `Start` with an end is gone.
- `PLang/app/module/loop/foreach.cs`: starts its `Body` for each item. It searches no step and marks no answer.
- `PLang/app/goal/step/action/serializer/Reader.cs`: a recovery's list is attached as a step's code is. So its loops know
  their actions, and an `on error`, `on cache` or `on timeout` in a recovery takes effect; before, it was never bound.
- A cancelled run starts nothing new, but a `write to` keeps what the action before it had answered. One that was cut off
  keeps nothing.

**After the review** (`.bot/loop-once/codeanalyzer/v1/report.md`)
- A chain read from formal is attached as a saved one is (`formal/reader.cs`, `Chain`), so a step's code that is written and
  run at once has its loops and clauses.
- A loop asks its chain for its `Body` at its first run, not when it is attached: the build puts a sort's write-back in
  after that, and it is an item's.

**Tests:** `goal/WrittenChainTests`, `LoopOnceTests` and `test/plan/loop-once` (the test designer's), `on/RecoveryClauseTests`,
`goal/CancelledChainTests`.

**Example**

```csharp
result = await action.Follow(result, context);
before = action;
i += action.Body?.CountRaw ?? 0;
```

**Left out, for the backlog:** a run saved inside a loop's item and resumed runs what the loop runs once more, and not the
items that remained (read, not run).
