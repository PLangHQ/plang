# cleanup: two bugs, and code nobody calls

Branch `cleanup`, from runtime2 a7c3f11fd. The lighter way: tests first, one review at the end, one full run on the last commit, two hours. Security isn't needed: nothing here touches permissions, keys or what comes from outside.

## Why

Two steps a developer would write don't do what they say:

- A cache bound on every request looks in the cache and never puts anything there. No error is given, so it looks as if it works.
- `if %done%, set %count% = %count% + 1` doesn't build at all, and the same `set` alone is wrong at the first answer 3 times of 10.

Beside them stands code that only tests call. Every branch that touches those files reads it, keeps it and tests it.

## What the developer sees

Before: every read goes to the disk. After: the same step's second read is from the cache. (Each step has an entry of its own, as with a cache written on it: decision 15.)

```plang
Start
- before each file.read, cache for 10 minutes
- call ReadNote, write to %first%
- write "changed" to note.txt
- call ReadNote, write to %second%      / %second% equals %first%

ReadNote
- read note.txt, write to %content%
- return %content%
```

Before: the deadline is set and never taken off, so what comes after is cancelled too (by reading, not run yet). After: it's on each sleep alone.

```plang
- before each timer.sleep, timeout after 100 ms
- sleep 5 seconds, on error key 'Timeout' set %late% = true
- sleep 10 ms                           / runs, with a deadline of its own
```

Before: refused by the build. After: it builds, and counts.

```plang
- set %count% = 0
- if %done%, set %count% = %count% + 1
```

The words of the first two are mine. What a developer says for "cache every request" is measured first (part 2), and the tests use the words that build.

## Part 1: a clause held by `on.event` runs whole (coder)

**What happens today.** `on.event(Event=%!app.module.file.read.on.start%, When="before", Action=on.cache(Duration="10m"))` adds one event, the side `When` names (`module/on/event.cs`, `Start`). A cache is two: before the start it looks, after it it stores (`module/on/cache.cs`, `Event` and `Bind`). A timeout is made the same way (`module/on/timeout.cs`).

Binding both sides isn't enough (plang-coder, run): an actor's after events run once, after the action's `on.error`, while its before events run at each attempt. So under a held timeout the action's `on error key 'Timeout'` never sees it, a retry leaves deadlines on, and a held cache keeps a recovery's answer.

**What it becomes.** An attempt of an action has a beginning and an end, and the clauses are what it begins and ends (`goal/step/action/attempt/this.cs`, internal).

- A cache or a timeout is **one** event, before the start. When it comes, it gives its clause to the running action's attempt, one held by `on.event` and one written on the action alike. It begins nothing itself.
- `Attempt`: the actor's before events and the action's own clauses, which only hand over; then the attempt begins them in order, the action is dispatched, and the attempt ends each one it began, last one first, whatever happened between.
- So a check bound before each read runs also when the cache holds the answer, whichever was bound first. And a held timeout and the action's own both hold, the tighter one first.
- What a clause knows between its begin and its end is its own, on the handler made for that run; nothing of it lies on the call's frame.
- `on.event` binds one event and answers it, so `unbind` takes it whole, a sub app takes it in whole, and `%!app.event.list%` shows one row. An unbind while the action runs ends what has begun.
- `When` isn't asked of a clause: its kind knows. A moment its kind doesn't run on is refused with `ClauseNoEvent`, as now. `on.error` stays as it is; it answers a failure, after the attempt.
- An action with no clause makes nothing new.
- `IClause`, `event` and `on` get no new member.

**Teaching.** `on/event.notes.md` says `When` is `before` or `after`; it gets that a clause runs on its own sides whichever is written, and one example with a cache. The builder writes it with part 2.

## Part 2: counting in a step (builder, measured first)

`set %count% = %count% + 1` needs `math.add(A=%count%, B=1); variable.set(Name=%count%, Value=%!data%)`.

1. **Measure as it is**, ten builds each, with names the teaching doesn't use: the `set` alone, as the body of `if %x%`, as the body of `if %x% exists`, with a minus and with a variable in place of 1. And the words for part 1: `cache every http request for 10 minutes`, `before each file.read, cache for 10 minutes`, `every http request times out after 5 seconds`.
2. **Read the whole prompt** of a failing one, the decider's and the writer's, as sent. Known so far: in an `if` the decider offers `variable.set` with no `math.add`, and the formal handed to the writer has no `if` around the body; alone, the writer leaves `A` out. The line handed over is made in `goal/step/pick/list` (`Prefill`) and `goal/step/pick/line`: an `if` opens its body only when `condition.if` is certain.
3. **Report the cause to me before changing anything.** If it's in C#, the coder fixes it; if it's in the teaching, the builder. No matching on a step's text.
4. **Done when** each wording builds right at the first answer in 10 of 10, and no wording that was right before is worse.

**Measured, and the cause** (plang-builder, 159cbf18b, `.bot/cleanup/builder/part2.md`). The `set` alone is right 10 of 10. In `if %ready%` it's right 4, 8 and 10 of 10 (plus one, minus one, plus a variable), in `if %ready% exists` 0 of 10, and no wrong first answer was saved by a retry. The writer can only use the actions the decider lists, and `math.add` isn't listed:

- Stage 1 asks which one module does the step's main work, and stage 2 asks only the top two of the answer (`pick/list`, `Asked`). A module a certain common action has already answered (`condition` by `condition.if`) still takes one of the two places.
- On the retry the writer writes `math.add(…); variable.set(…)`, which is right, and it's refused: an action the decider didn't list is asked about in the main work and in a recovery, but refused unasked in a condition's body (`Agree`). `build-checks` left the body out only because the question's words weren't measured for one.
- `cache every http request …` is the same rule from the other side: `on.cache` is certain, that settles `on`, and `on.event` is never offered.

**What changes:**

| What | Who |
|---|---|
| A settled module takes none of stage 2's places: the two are the first two of the modules still open. The step's own main module is asked as today; another needs 0.1 or more of its own, and 0.2 or more of what the settled ones leave (`Part`). In the decider's fixture (78 steps) that asks two more questions | coder |
| An action in a condition's body the decider didn't list is asked about, as one in the main work is: a place of its own (`Place.Body`), standing on 0.9. One held by an option's call or an event stays refused | coder |
| That question's words, in `confirm.template` | builder, measured |
| A certain clause (`on.cache`, `on.timeout`, `on.error`) doesn't settle module `on`, since it's never the step's main work (decision 12) | coder |
| `variable.set`'s note "`set %x% = …` is one variable.set" against math's own example; the `variable` module's description says nothing of `exists` | builder |

`math.add` doesn't become a common action: that asks more of every step in every program, and helps only math. The rule above helps any module in an `if`.

**The bar:** in `if %x%`, right at the first answer 10 of 10. In `if %x% exists`, right after the retry 10 of 10, since the decider gives math 0.01 there. If the retry doesn't get there, the refusal's words come next: today it says "expected ," where it should say that a calculation is an action of its own.

## Part 3: code nobody calls (coder)

Checked against a7c3f11fd: production calls none of these.

**Goes now** (not on the locked surface):

| What | Where |
|---|---|
| `GetOrCreate` | `actor/context/this.cs:290` |
| `FromException` on `GoalError`, `ProgramError`, `ServiceError` | `error/` |
| `ActionError`'s constructor that takes a step | `error/ActionError.cs:14` |
| `build.load`'s `Path` option, and its teaching | `module/build/load.cs` (moves the decider's pins) |

**Goes too, on the locked surface** (Ingi's yes to all of them, 2026-12-29, decision 6). `grepCount` goes once test 5 is seen green:

| What | Where | What does its job |
|---|---|---|
| `%text.grepCount("x")%` | `text`, `IGrep`, its teaching file | `%text.grep("x").count%` |
| `path.WithExtension`, `path.InFolder` | `path`, file and http | nothing needs it |
| `number.ExactEquals`, `number.ToBigInteger` | `number` | `Equals`; the kind |
| `Data.Parent` | `data/this.cs:107` | the path it was read for is handed on instead (decision 7); it keeps a whole file in memory for one field |
| `DynamicData`, `computed` | `data`, `type/item/computed.cs` | nothing makes one |
| `IWriter.Value(object?)` | `IWriter` and each writer | `value.Output(writer)` |
| `variable.Convert` | `type/item/variable/this.cs:364` | the parser |
| `InAttribute` | `View.cs` | nothing is marked with it |
| `math.intdiv`'s `Precision` | `intdiv.cs`, `number.IntDivide` | nothing: the option changes no answer |

`Data`'s constructors keep `parent`: a Data's path and context are made from it at birth.

A test that exists only for one of these goes with it. A test of real behaviour that reaches it this way moves to the door production uses: `SensitiveReadOnceTests` and `SensitiveSettingWriteTests` make a `DynamicData`, and need a variable production has (`%list.random%`).

## Part 4: small ones in the same code (coder)

- `option.Stand` calls `context.call.Stand(_frame)`, not `Leave` by hand (`goal/step/action/option.cs:76`).
- `BuiltGoalWalkTests` asks `goal.Invalid` of each built goal too, so an option that went is named the day it goes. It then shows every goal part 3 makes old; the builder builds those again.
- The comments that describe nothing: two in `type/item/source.cs` (`Mint`, `Ready`), and the summaries that name members that are gone (`data/this.cs:344`, `kind/json/converter.cs:77`, `type/this.cs:23`). Read each against the code first.

## Patterns

| Part | Pattern | How |
|---|---|---|
| 1 | one question, one answer, on the element (12) | where a clause runs is the kind's own answer; `on.event` stops choosing |
| 1 | a flag means a missing owner | the attempt owns what begins and ends with it; no `Spent`, no `Hit`, no "is this one of the attempt's" |
| 3 | one door | `grep(...).count`, not a second member for the number |
| 4 | one door | `call.Stand` |

## Tests

First, and red before the change. plang tests at the path of what they test, under `test/plan/cleanup/`.

plang:
1. a cache bound on every `file.read`: the same step's second read is the first's answer though the file changed
2. unbound, the next read is the disk's
3. a timeout bound on every `timer.sleep`: a long one fails with `Timeout`, and the next step runs
4. counting as the body of an `if`: true counts, false doesn't
5. `%text.grep("x").count%` gives how many lines match

C#:
- `When` written `before` or `after`: the same one event for a cache, and it hits either way
- `BoundCacheTests` binds once, not twice; its claims stand
- unbinding it leaves none, and a step bound twice loses only its own
- a sub app takes it in, and with `Sub="none"` not
- under a held timeout, the action's `on error key 'Timeout'` takes it, and a retry leaves no deadline on; under a held cache, a recovery's answer isn't kept
- a check bound after the cache runs on a hit too
- a held timeout and the action's own: the tighter one's `Timeout`, and nothing left on
- `on.cache` held on an error, and `on.error` held on a start, are refused with `ClauseNoEvent` (no test says this today)
- `on.error` held on every action's error works as before, `permission.check`'s os event too
- the built-goal walk is red for a goal that names an option that went

## Not in this branch

Each stays in `.bot/architect/backlog.md`.

- The birth cost Ingi said yes to, and the loader that asks the disk four times: the next small branch.
- A status with a variable in it goes out as 400: `Redirect` and `Limit` do the same, so it's one fix for all options with members.
- `ToBooleanAsync` and the other old names (some 70 places), and the compound names.
- The disk's `List` that goes down folders, `as goal`, `list<goal>`, the 56 bytes of `as`, a row's error inside a text.

## Decisions

**Replaced:**

| Decision | By | What changed |
|---|---|---|
| 2, the half about sides | 11 | a clause is one event, not one for each side; that `When` isn't asked stands |
| 3 | 11 | there is no pair to take off together |
| 10 | 12 | the decider isn't told no; a certain clause settles no module |

1. The branch holds the two bugs, the dead code and the small ones above. (Ingi, 2026-12-29: "Yes on cleanup", with the two bugs.) What goes in from the list is the architect's cut.
2. `When` isn't asked of a clause held by `on.event`: its kind knows where it runs. So `after`, held with an `on.error`, binds where it was refused. (Each side an event of its own: replaced by 11.)
3. (Replaced by 11: there is one event, so there is no pair to take off together.)
4. `IClause` stays as it is.
5. Part 2 is measured, and its cause reported, before anything is changed.
6. All of part 3's second table goes from the locked surface. (Ingi, 2026-12-29, through plang-orchestrator: "1", all of them, of "may the public members nobody calls be removed from the core?") The surface golden is re-pinned with this decision, and only these names leave it.
7. `Data.Parent` had readers after all, inside `Data`: four that make a new Data over the same value handed it on, for its path alone. They hand the path on instead. A copy under a name (`Copy(name)`) is a slot of its own, and its path is its name; every other copy keeps its path. (plang-coder found it; the architect's search had missed it.) The plang name `%x!parent%` went with the member, which the full run showed: nothing in `os/`, `test/` or the docs reads it, and the one test of it goes.
8. A module that a certain common action has settled takes none of stage 2's two places. (The builder's cause; the bars from the architect's count over the decider's fixture.)
9. An unlisted action in a condition's body is asked about, not refused. This replaces `build-checks`' "a body is refused as today", which waited for measured words. One held by an option's call or an event is still refused.
10. (Replaced by 12: a "no" for them leaves the clause an event holds unlisted, so it's refused, and without its teaching. Measured, 0 of 10.)
11. A clause belongs to the attempt, which begins it and ends it; its event only hands it over. (plang-coder found that two events bound right still run at the wrong times, and asked for a member on `event` that says which; the architect chose this instead, since it needs none and gets two cases right that the other doesn't: a check bound after a cache, and two timeouts on one action.) The tests that change with it: a cache's and a timeout's sides are `start.before` alone, a step run twice binds 2, not 4, and unbinding has one event to try.
12. A certain clause doesn't settle module `on`: it's never the step's main work. So `on.event` is asked about, and the clause stays listed with its teaching. (plang-builder's proposal; in the decider's fixture no step asks anything else.)
13. The clause written first is outermost, so the order written decides about a success that comes too late: `cache …, timeout …` keeps nothing, `timeout …, cache …` keeps it, though the step answers `Timeout`. It was the other way round, by accident; a test for each.
14. On a step the decider sees an `if` in, a question's answer is what the `if` asks, so no set is handed it as its value. And the two refusals that led a writer to `set %tally% = 1` say what to write instead: a calculation is an action of its own, and a number left out goes to the action that needs it. That an answer reads a variable as often as the words do isn't checked (backlog).
15. A held cache keeps the key a cache has: who runs the action, where it stands and what it runs with. So two steps that read the same file each have an entry of their own. The plan's example and two tests had it otherwise; they read through one goal now. Whether a held cache should be shared between steps is a question for Ingi (backlog).
16. A clause held on what has no action (a step, a goal, one step's own action) is refused with `ClauseNoEvent`: it was bound and never ran.
