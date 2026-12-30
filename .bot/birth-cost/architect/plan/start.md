# birth-cost: a request makes only what it asks for

Branch `birth-cost`, from runtime2 13682d2fa (`cleanup`). The lighter way: tests first, one review at the end, one full run on the last commit, two hours. Security isn't needed: the gate itself doesn't change, it's only asked fewer times.

## Why

Every app, every request and every goal makes things nobody asks for, and the loader asks the disk the same question again and again. It isn't much in one place, but every program pays it at every start and a web server at every request.

Measured before (the codeanalyzer, `.bot/schema/codeanalyzer/v30/birth-cost.md` and `.bot/permission-gate/codeanalyzer/v5/profile.md`). The code has changed since, so the tests measure each number again before it is mended.

| | A small request | A root start |
|---|---|---|
| Then | 209 KB | 3,600 KB |
| Made and never asked for (part 1) | about 32 KB | about 220 KB |
| Asks of the disk that were answered already (part 2) | none | about 100 KB |

## What the developer sees

Nothing new: the same steps, the same answers, the same errors. A program starts with less, and a request costs less. So there are no plang tests for it, and `test/plan/` gets nothing.

## Part 1: nothing is made before it's asked for (coder)

One rule for all of them (pattern 11): the first who asks has it made, and what nobody asks for is never made. Where the object is shared by apps or by parallel runs, two who ask at once get the same one, as `action.Property` and `call.Tags` do it today.

| # | Where | What is made today | What it becomes |
|---|---|---|---|
| 1 | `type.Owns` (`type/this.cs`) | a function object for each of the 142 types, at every ask of which type owns a C# class | the question is asked of each type with nothing made |
| 2 | `actor/context/this.cs` | the dictionary of values, the stack of deadlines, the trace | each at its first ask. The trace still says when its context was made, not when it was asked for |
| 3 | `actor/setting/this.cs`, `Get<T>()` | a `Data` at every read of a setting, only to carry an error | only for a setting that doesn't open |
| 4 | `call/this.cs` | a lock and a set of names on every frame | the names at the first name; the lock goes, if something the frame has can do its job |
| 5 | `goal/step/action/this.cs` | each action's moments, its empty child steps and its empty defaults | the moments at the first clause, the other two at their first ask |
| 6 | `type.Alias`, `Internal`, `IsNested`, `Values` (`type/this.cs`) | the type's empty kind, only to be asked something it never answers | taken out again (decision 4): it saved one empty kind for each start |

Each is a private change in a class. No member comes or goes on a locked surface, and the surface golden doesn't move. If one can't be done that way, it's left out and I'm told.

## Part 2: a built file is asked about once (coder)

Loading one goal asks about its `.pr` four times (`goal/list/this.cs`): is it there (`Unbuilt`), what are its size and time (`Decode`), the same again inside `path.Read`, and then the bytes.

What it becomes, two asks of the gate: one for size and time, which also says whether it's there, and one for the bytes. The filesystem itself sees 4 stats and 1 read today, and 2 and 1 after, as `Bytes` looks once more before it opens the file (see "Not in this branch").

- The one stat is the goal's stamp, and it is from before the bytes, as now: a file changed while it's read is read again at the next use.
- A `.goal` with no `.pr` still answers `GoalNotBuilt`, and what is bound before a goal loads still doesn't run for it.
- `path.Read` stays as it is: a step that reads a file gets what it gets today. Only the loader stops asking what it knows.
- The one stat comes before what is bound before a goal loads, as it is also what says `GoalNotBuilt`. If such an event changes the `.pr`, the goal is read once more at its next use.
- A stat that is refused is the load's answer, with its own error. One whose question waits is `PermissionDenied` for the `.pr`, as a file's content has it: whoever loads takes a success as holding a goal, and an event file would go unbound with nobody told.
- The event folders (`event/list/this.cs`, `Files`), and the folder beside a caller (`goal/list/this.cs`, `Beside`): the listing itself says that a folder isn't there, so nobody asks that first. A folder that can't be listed is passed over, as now.

A root request makes 30 asks today. After: about 18.

## Not in this branch

- What was to be looked at first: an item's `event.on` (the event door, locked), the type of a value born from C#, the walk that looks for links (security's code), a kind for every file format, a step's warnings and properties. They stay in the backlog.
- A read's second look at whether the file is there (backlog, "A read asks twice"). `Bytes` asks whether it is a plain file before it opens it, which also keeps it from a pipe that never ends. That is worth a look of its own.
- The cost of one ask of the gate (6 to 9 KB).

## Patterns

| Part | Pattern | How |
|---|---|---|
| 1 | the first asker loads it (11) | nothing is made at birth that a run may never ask for |
| 1.4 | one door | the frame's own dict or list guards itself; no object beside it only to be locked |
| 2 | one question, one answer (12) | size, time and "is it there" are one question, asked once |

## What goes

`Unbuilt`'s own ask of the disk; `Decode`'s second stat; the ask before a listing in `Files`; `_tagging`, if its job has an owner.

## Tests

First, and red before the change. C# only.

Bytes, in `BirthTests` and in its way: what one birth or one ask allocates, with a bound between the bytes before and after the change, never "measured plus a few percent". Each says in its `Because` what it guards.
1. which type owns a class nobody owns
2. a context's birth; and a trace asked for later says its context's time
3. a setting read again; and one whose saved row was refused still throws why
4. a frame with no arguments and no tags; and two branches that tag one frame at once keep both tags
5. a catalog action's birth, and a program action's; and a clause read after an action still binds and runs
6. gone with row 6 (decision 4)

Asks, with a filesystem that counts (as `RealPathGateTests.Counting`):
7. a goal loaded once: the filesystem sees 2 stats of its `.pr` and 1 read (4 and 1 today)
8. loaded again, unchanged: one stat, no read; changed on disk between: read again, once
9. changed while it is being read: the next load reads it again
10. no `.pr`: `GoalNotBuilt`, and what is bound before a goal loads hasn't run
11. an event folder: listed once for each actor that loads it, never asked whether it's there first; one that isn't there gives no error

A behaviour that has a test already gets no second one: say which test holds it.

## Done when

The tests are green, the bench shows a root request, a root start and a sub app's request lower than runtime2's row, on the same machine and measured the same way, and nothing held grows with the number of requests.

## Decisions

1. The branch holds the plain ones (Ingi's yes, 2026-12-26) and the loader's asks (Ingi, 2026-12-30: "Yes" to starting it). What was to be looked at closer first stays out.
2. The loader goes to two asks, not one: one ask would need a new member on `path`, which is locked, for the last few KB.
3. After the coder's reading (2026-12-30): the numbers in test 7 are the filesystem's; a refused stat is the load's answer, and a waiting one is `PermissionDenied` (the coder's, in place of my "as it is"); `Beside` goes with `Files`; the child steps' type is kept in a private field of the action.
4. Row 6 is out (the codeanalyzer counted it: 146 empty kinds for each root start in place of 147, none for a sub app's request). The `Owns` loop that came with it stays. Its other findings: 2 stays as the plan states the order, 3 is in the backlog, 4 to 6 are done (df43bba7f).
