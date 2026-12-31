# v2: tests for events on tables

Brief: `../../architect/plan/brief-tests-events.md`. Nothing of the events is built, so each test is red before the code.

- **plang** (`test/plan/db/module/on/event/`): E1, E2, E3 (two), E4 (three), E5 (two), E9, E10, E11, E12, E17, each a small app
  run by a `.test.goal`, in words. Lines in `test/plan/db/start.goal`. No `.pr`: the builder's.
- **C#** (`PLang.Tests/Modules/App/Modules/db/EventTests.cs`): E13, E14, E14b, E14c, E15, E16, E18 to E22, with `Program` and
  `Built`. The binding steps are in one place (`EventSteps.cs`), with the path of a table's moment written once (202).
- **Not written:** E16b (no interface yet by which a provider hands rows to an event, so a provider written in the test has
  nothing to implement) and E23 (no column can hold a secret yet: a value comes back from the database as plain text).
- Each C# test is checked red for the right reason, and once with the binding switched off, so that what stands before the
  events (its SQL, its set-up) is known to work today.
