# permission-gate: test plan

Rows are `.bot/permission-gate/architect/plan/test.md`'s.

| Rows | Where | Tests | Today |
|---|---|---|---|
| 2 to 12 | C# `permission/GateEventTests.cs` | 24 | 21 red, 3 green (9, 10, 7 given-read-step-writes) |
| 13 to 13f | C# `permission/GateStaysTests.cs` | 13 | green |
| 14, 15, 17, 18 | C# `permission/GateListingTests.cs` | 6 | 14, 15 red; 17, 18 green |
| 22 | C# `permission/GiveBuildTests.cs` | 3 | `Always=true` builds: red; both together refused: red; `Expires` alone: green |
| 23 | C# `permission/GiveOptionTests.cs` | 2 | red |
| 1, 5, 13, 16, 19, 20, 21 | plang `test/plan/permission-gate/` | 7 | not built yet |

C# paths are under `PLang.Tests/Modules/App/Modules/`. Shared fixture: `permission/GateFixture.cs`.

Named changes for stage 3: a test that said `Run=true` says `ForTheRun()`, one that gave with no option and meant for
good says `ForGood()` (`PLang.Tests/Shared/Giving.cs`). Each answers for the catalog of the day, so what the tests
assert holds before and after.
