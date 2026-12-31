# codeanalyzer v23: db-stage1 run 7, after security v11

**Verdict: the fix is CLEAN; one question for Ingi (status `question`).**
**Next: Ingi's answer through the architect, then coder if it changes anything, else security.**

Code judged: `24be478b6` (production `e3472c457`), diff from `4e8c00e37`: `goal/step/action/this.Fingerprint.cs`,
`module/db/source/list/this.cs` (read whole), `DataSourceStackTests`. `DataSourceStackTests` 38 of 38. The C# sweep and
`plang --test` not re-run (the coder's gate is on this code). `Tools/ObpScan` not run.

## The question: a cached `call` whose goal picks the database itself

```plang
Start
- call Read, cache 5 minutes, write to %answer%

Read
- set data source users/%user.id%
- select one product from orders, write to %seen%
```

**Run for user 1, then user 2: user 2 gets user 1's row** (run in C#: a throwaway test in `DataSourceStackTests`, answers
`a,a`, removed). By reading, the same with `in data source users/%user.id%` in the step.

The fix puts into the key the data source that holds where the `call` stands. What the called goal picks is chosen after
the lookup, so the key can't hold it. The coder has it in the backlog ("To decide"). The plan and security's section say
one user never reaches another's rows, and a database for each user is what a developer would trust to keep that.

Choices:

1. **An answer that used a data source with a variable, one the key doesn't hold, isn't kept.** Nothing changes for the
   developer, the call is just not cached. The db module has to tell the cache; how is the architect's (maybe a member).
2. The same, but the step stops and says to cache the `select` inside, or to name a `key`.
3. A `cache` on a `call` must name a `key`. Simple, and changes every cached call.
4. Leave it, and document it: what a cached goal reads, it has to be passed.

I'd take 1: it is never wrong, and needs no words from the developer. A called goal that only has `%user.id%` in its
SQL's values has the same fault and is older than the branch; the same answer may or may not cover it.

## Findings in the diff (none blocking)

### 1. Pattern 10 (one door) / "every catch answers `ex.Error`": the key drops the data source when it can't be told
`module/db/source/list/this.cs:196`: `catch (AppException) { return []; }`. A part of a key that keeps one user's rows from
another should not become "none" on an error: it takes `DataSourceUnread` and a store that is busy too. For a `db` action
with no other fault the two sides fail together, so a wrong answer needs the first read of the app's store to fail for one
user and not for the action right after, then a second user whose name can't be told. Narrow, by reading.
**Form:** let `Part` throw, and `Add` answer the error (it already answers `error?`). Trivial, for the coder's next change.

### 2. Pattern 12 (one question, one answer): which data source an action says is worked out twice
`source/list:191-193` writes out seed, then step, then setting, which the generated `Resolve`
(`Emission/Property/Data/this.cs:174-184`) already does for `Source`. It leaves out the frozen default (there is none
for `Source` today). Held by a test today (`setting`, red when broken); a new layer in the cascade has to be written here
too. One door would be the property answering what it would be; that is the locked core's, so no change now.

### 3. Who knows what
`action.Fingerprint` (core, `this.Fingerprint.cs:25`) now asks the db module's list by name. Internal, no member added.
The next module whose state changes what a step answers adds a line there. For the architect, with the cleanup.

### Small
`source/list:177`: `frame.SetItem(source!)` sends null on purpose, to take the item away; the `!` says the opposite. The
comment above carries it.

## Behaviour checked
- The key and the run choose alike from a clause frame (it is skipped in `Place`, and sets no `Event`).
- A retry that can't tell its name now clears the frames; an event's catch covers the name's values only. v22's two small
  ones are fixed.

## Mutations (announced, reverted, tree clean), each caught

| Broken | Red |
|---|---|
| The data source left out of the key | `ACachedAnswer_IsItsDataSourcesOwn` set, said, setting, called |
| `Part` doesn't ask the setting | `…(setting)` |
| Only a name that resolves touches the frames | `AnEventsGoalAfterARetryWithNoName_IsNotOnTheFirstTrys` |
| The event's catch takes `Find`'s errors again | `AnEventsGoalBeforeAStepOnNoDataSource_WritesNowhere` |

## Bench
planghost (i5-11300H), `TieredPGO` off, part `db` only (the diff is on no birth, request-bare or build path), two runs,
rows in `record.md`. Against v22's rows: bytes the same everywhere. `data` insert 86.4 us (86.4), select 39.7 / 38.2
(38.0, 38.6). In the sources table the `data` insert read 54.2 once and 48.1 the second time (47.2, 47.5): noise. One
`at once` p99 was 99.8 ms in the second run (16.4 in the first), none failed; the diff is not on that path.
The cost of a cached step's key (now a walk of the stack, also with no database) was not measured.

## Verdict: CLEAN for the diff; QUESTION on the cached call
