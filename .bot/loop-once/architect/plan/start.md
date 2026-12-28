# loop-once

What follows a loop in its step is run by the loop, and by nobody else.

**Status:** built, reviewed and documented, 2026-12-28. Ingi: "Yeah, let's fix this." What was decided on the way is in the log, `../summary.md`.

**The lighter way:** small, no new member in the locked core, no permission or key touched. One review at the end.

## Why

```plang
- foreach %orders%, call Ship order=%item%, on error call Noted
```

Order 2 of 3 fails. Order 1 is shipped, 2 fails, `Noted` runs, and then `Ship` runs once more, after the loop has ended: with the value `%item%` had before the loop, or "Variable %item% is not set" when it had none (plang-builder, run 2026-12-28, with 1, 2, noted, 9).

## The rule

**A loop runs the actions after it, once for each item, and the step never runs them.** That holds however the loop ends: it went well, it failed, `on error` recovered it or ignored it, a cache answered for it, an event cancelled it.

## What the developer sees

```plang
- foreach %orders%, call Ship order=%item%, on error call Noted
/ 1, 2, noted. Nothing after that

- foreach %orders%, call Ship order=%item%, on error call Noted, write to %result%
/ %result% is what Noted answered, as after any other action that is recovered

- call Pay, on error foreach %admins%, call Notify admin=%item%
/ each admin is notified. Today none is: Notify runs once, outside the loop, and the step succeeds
```

## Where it goes wrong (read; the first and the last also run)

- The loop marks its answer as handled (`PLang/app/module/loop/foreach.cs`, `Start`, the last lines), and the step's chain stops at an answer with that mark (`PLang/app/goal/step/action/list/this.cs`, `Start`). Another answer in the loop's place has no mark, and the chain goes on into the loop's own actions:
  - a recovery's, or an ignored error's (`PLang/app/module/on/error.cs`, `Catch`);
  - a cache's hit, or a cancelling event's: `Attempt` in `PLang/app/goal/step/action/this.cs` clears the mark on them.
- The loop asks its step's code for what follows it (`Step.Code.After`). In a recovery it stands in the recovery's list, not in the step's code, and finds nothing. The recovery's chain then runs `Notify` itself, once.

One cause: what follows a loop is a fact of the list it stands in, known before anything runs, and today it is a mark on an answer (a flag is a missing owner) and a search from the outside (pattern "a birth fact, not a search"). The mark following every answer isn't the fix.

**As built:** the loop knows the chain it stands in and asks it, once, for the actions that are the loop's (`Body`). The chain steps over them however the loop ended, and runs the `write to`s itself. A recovery is a chain like any other, so its own clauses take effect too, where they were passed over without a word.

## Watch for

- The keeps at the end (`write to %r%`) keep the loop's answer, `{count, complete}`, as today, and a loop that fails and isn't recovered keeps nothing. After a recovery they keep the recovery's answer.
- A `return` in an item still ends the goal, and a cancel inside an item still leaves `{count, complete: false}`.
- `Handled` has other users (an event that cancels, a cache hit). Only the loop's own use goes.
- A loop in parallel answers a task at once; what follows it is the loop's there too.

## Tests

| # | What | Expected | Kind |
|---|---|---|---|
| 1 | the first step above, `Ship` failing on 2 of 3 | 1, 2, noted | plang |
| 2 | the same with `%item%` set to 9 before the loop | 1, 2, noted; `%item%` is 9 after | plang |
| 3 | the same with `on error ignore` | 1, 2; the step after it runs | plang |
| 4 | the same with `write to %result%` | what `Noted` answered | plang |
| 5 | `call Pay, on error foreach %admins%, call Notify admin=%item%` | each admin once | plang |
| 6 | `on error retry 1 time` on a loop whose item fails the first time | the loop from its first item again, and nothing after it | C# |
| 7 | a loop answered from the cache | no item runs, and what follows it doesn't either | C# |
| 8 | an event before the loop that cancels it (`on.cancel`) | the same | C# |
| 9 | a loop in a loop, a loop in an `if`'s body, each with a failing item and a recovery on the inner one, then on the outer one | each action once for each item that got that far | C# |
| 10 | a loop in a recovery, with a keep, with an item that fails, and with an `on error` of its own | as a loop in a step | C# |
| 11 | what holds today: `ForeachChainTests`, `ForeachErrorPropagationTests` | unchanged | C# |
