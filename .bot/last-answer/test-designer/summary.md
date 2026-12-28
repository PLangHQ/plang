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

The plang goals are built and run, and "Today" is filled for every row. Coder and architect are told.

- Rows 29 and 43 expect the refusal to say "the step names" and "used by nothing".
- Row 28 only holds the line: a file written to a channel is held once, not twice.
- **Rows 24 and 25 can't go red under `plang --test`:** a test's output channel holds nothing while it writes. Row 24
  has a C# test on a stream channel (times out). Row 25 shows only in a real run of
  `module/output/write/asked/A`; no test reproduces it.
- Row 22 reads what `Check` kept first: after a save, `%!data%` is the save's answer.
- A file inside a text is written as its path; to see content, write the value alone.

## Rows 48-60 (from the reviews, decisions 14-19)
| Rows | Where |
|---|---|
| 48, 49, 60 | `builder/DataBuildTests.cs` |
| 50-56 | `llm/CallerDataTests.cs` |
| 57, 58 | `snapshot/SavedDataTests.cs` |
| 59 | `goal/CalledGoalDataTests.cs` |

## Rows 62-70 (decision 25: nothing is worked out for an event before it asks)
| Rows | Where |
|---|---|
| 62, 64 | `test/plan/last-answer/module/file/save/` (with the builder) |
| 63, 65-70 | `event/ActionOptionsTests.cs`; only 63 is red before the coder builds |

- In an event's goal the look at `%!data%` goes first: any step's answer replaces it.
- `app.module.list` is the list of modules: a `list` action's event is `app.module["list"]["split"]`.

Also a signed-variable guard in `channel/StreamWriteTests.cs`, and one row each repaired in `ScopeTests` and
`ReturnTests` after the coder's changes.

- A step whose error is ignored leaves an empty `%!data%`: read what a goal left in a recovery, not after an ignore.
- Progress is reported every half second and at the end, and the end's report carries a failure.
- Row 60 finds the decider's question by the template's words, not by its id.

Row 57 turned round (decision 21): a goal's last answer is **never** saved. A test of it must open the content first
(a `list.split` of `%!data%`), or the snapshot holds only an unread file and the test passes for nothing.

Rows 22 and 61 (decision 22, no `%!data%` is saved, a handed one neither) are in `snapshot/SavedDataTests.cs`.
An ask inside a goal that an event calls doesn't make the run wait (seen with a literal question too), so row 22 saves
the run inside `Check` instead.

A resumed run has its own memory: see what it kept in what a later step does, never in the asker's variables.

**At 2038edf47:** the plang plan tests pass (13/13). In my C# classes the only reds are the three Key tests (rows
33/34); row 61 is green. Plang rows were last run at 5f1e771ae (13/13), before decisions 16/17.

**Left:** rerun the plang rows and rows 33/34/60 when the coder has built them.

## Slow tests (commit 18ac1fab7)
- `SchemaFixture.Together`: a class's `[Explicit]` tests that don't disturb each other run one after another in one
  child process; each still passes or fails by its own line, and one never reported as passed fails. 41 children
  became 10. A test needing a per-case value (`which`) still has its own (`Alone`).
- The forced-collection tests of `SchemaWholeTests` (S212r) and `SchemaStoredTests` (S537) run in children of their
  own, where a full collection has little to pay for.
- Not changed: sizes (no evidence a smaller one still catches), the held-folder races (1,000 tries is needed), and no
  test dropped as a duplicate.

## Code example
A refused answer is asked again; the test reads that the writer was asked twice and what was saved:
```csharp
var taken = await Taken(["divide %price% by 2", "write out \"b\""], [Divide, Said], [Kept, Said]);
await Assert.That(taken).IsFalse();
await Assert.That(_requests[1]).Contains("used by nothing");
```
For the fake decider: it must be certain only of actions both answers hold, and choose each step's main action
(`s0_@module`, `s0_<module>`), or every answer is refused for its picks and a test is red for the wrong reason.
