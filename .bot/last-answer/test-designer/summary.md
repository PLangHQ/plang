# last-answer, test designer

**Version:** v1

## What this is
`%!data%` is to be the last data given to the goal you're in: first what came in, then each answer. The branch also
stops a write from waiting on itself, adds build checks, and pins guards `permission-gate` left untested. The rows are
in `architect/plan/test.md` (1-47).

## What was done
| Rows | Where |
|---|---|
| 1-9, 24, 25, 40, 47 (plang) | `test/plan/last-answer/` |
| 10 | `schema/SchemaDataTests.cs` (S827, S828 run again) |
| 11-17, 22, 23, 42 | `event/EventDataTests.cs` |
| 18, 41 | `goal/CalledGoalDataTests.cs` |
| 19, 20 | `on/RecoveryDataTests.cs` |
| 21 | `channel/ChannelDataTests.cs` |
| 26-28 | `channel/StreamWriteTests.cs` |
| 29-34, 43-46 | `builder/DataBuildTests.cs` |
| 35-39 | `permission/GateLookTests.cs` |

Older channel tests (C# and plang) read `%!data%` where they read `%message%` / `%where%`.

"Today" is filled for the C# rows. **Left:** the builder builds the plang goals, then run them, fill their "Today",
and send the coder the hash and tell the architect.

For the coder: rows 29 and 43 expect the refusal to say "the step names" and "used by nothing". Row 28 is red today:
a stream channel's write reads a file's content whole.

## Code example
A refused answer is asked again; the test reads that the writer was asked twice and what was saved:
```csharp
var taken = await Taken(["divide %price% by 2", "write out \"b\""], [Divide, Said], [Kept, Said]);
await Assert.That(taken).IsFalse();
await Assert.That(_requests[1]).Contains("used by nothing");
```
For the fake decider: it must be certain only of actions both answers hold, and choose each step's main action
(`s0_@module`, `s0_<module>`), or every answer is refused for its picks and a test is red for the wrong reason.
