# cleanup: the coder's summary

**Version:** v1, no version folder: the plan is the architect's, `.bot/cleanup/architect/plan/start.md`, and its decisions 1 to 14 are at that file's end.

## What this is

Two bugs, and the code nobody calls.

- A cache or a timeout bound on every action (`before each file.read, cache for 10 minutes`) never did its work: only half of it was bound.
- Counting in a step (`if %ready%, set %tally% = %tally% + 1`) was refused by the build, or built as something else.
- The core held members, classes and a table of conversions no production code called.

## What was done

**Part 1, a clause belongs to the attempt** (56da136ec, 089d5443f)
- `PLang/app/goal/step/action/attempt/this.cs`, new and internal: one attempt of an action. It begins the clauses it was given, in order, and ends those that began, the last one first. The clauses an actor's events hold come first, so they are outermost.
- `attempt/IClause.cs`: `Begin` and `End`, which `module/on/cache.cs` and `module/on/timeout.cs` answer. What a clause knows between the two is a field on its handler, made for that run.
- A held cache or timeout is one event, before the start. All it does is hand its clause to the attempt (`action.Take`). `When` isn't asked of a clause.
- What cuts an attempt while a clause begins or ends goes on up once every clause has ended, unless a deadline further out answers for it with `Timeout`.
- A clause held on what has no action (a step, a goal, one step's own action) is refused with `ClauseNoEvent`: it never ran.

**Part 2, the build** (823bc6dda, 6a22d0665, 49853afd3)
- `goal/step/pick/list/this.cs`: a settled module gives its place to the next one; a certain clause settles no module.
- An unlisted action in a condition's body is asked about, not refused.
- A question's answer on a step with an `if` is the `if`'s, never what a set keeps (`IsTest` in `goal/step/action/this.cs`).
- Two refusals in `goal/step/this.Validate.cs` say what to write.

**Parts 3 and 4, what nobody calls** (98557e3ff, 64f41e4f0, b48fe9e10; the surface re-pinned in d7370ff1b by decisions 6 and 7)
- Both of the plan's tables, with the tests that existed only for them, and the three small ones.
- With `Data.Parent` a plang name went too: `%x!parent%`. Nothing in os/, test/ or the docs reads it.
- A copy of a Data hands on its path, not its parent, so a value kept from a part of a file no longer keeps the file.

## Code example

```csharp
// on.cache's event: before the start it hands the clause over, and begins nothing itself
? new(item, name, when, clause, (handler, action, result, context) => action.Take(clause, (OnCache)handler, result, context))

// action.Attempt: the befores, the clauses begun, the work, the clauses ended
if (attempt != null && answer is { Success: true, Handled: false })
    answer = await attempt.Begin(answer, context);
…
if (attempt != null) data = await attempt.End(data, context);
```

The order written decides whether a late result is cached: `timeout …, cache …` keeps it, `cache …, timeout …` doesn't (decision 13).

## After the review (`.bot/cleanup/codeanalyzer/v1/report.md`)

No product bug. Three lines could be taken out with every test green, and one lookup was made twice.
- `HeldClauseAttemptTests` has a test for each line, seen red with it out: a clause inside a cache that hits never begins; a retry has none of the clauses of the try before; a caller's cancellation while a clause begins goes on up, past `on.error`.
- The lookup in `clause/this.cs` stays by name: `module.Actions` is private, and the module registry is locked. It is asked only when a clause is bound.

## State

- Green on 089d5443f: the 128 test classes outside Data that touch events or clauses, with BuiltGoalWalkTests (2,473 tests), the Data suite (978) and SurfaceTests. After it, HeldClauseTests alone (21), for the one row added.
- The full run on 49eb9d87b: Modules 7,232, Types 1,311, Wire 714, Data 978, Generator 207, Runtime 1,659, `plang --test` 567 (1 skipped). Two red, both in Modules: the one below, and a test of `Data.Parent`, which went with the member after the run.
- `ModulePageTests` has one red here, `ATeachingFileThatCantBeRead_…`: the container runs as root, which can read every file.
- `RequestAppsLeaveNothingBehindTests` is red when run alone and green in its suite, on 6de9614ff without part 1's code too.

## What's left

The merge. The teaching, the `.pr` of `test/plan/cleanup/`, the review and the docs are in.
