# permission-gate: test plan

Rows are `.bot/permission-gate/architect/plan/test.md`'s. Counts and colours are on the code before the fix.

| Rows | Where (`PLang.Tests/Modules/App/Modules/permission/`) | Tests | Today |
|---|---|---|---|
| 2 to 12 | `GateEventTests.cs` | 25 | 21 red; green: 9, 10, 7 given-read-step-writes, 11 timeout clause |
| 13 to 13f | `GateStaysTests.cs` | 13 | green |
| 14, 14b, 15, 17, 18 | `GateListingTests.cs` | 8 | 14, 14b, 15 red; 17, 18 green |
| 24 to 27 | `GateWaitsTests.cs` | 6 | all red |
| 22 | `GiveBuildTests.cs` | 3 | two red; `Expires` alone green |
| 22b, 23 | `GiveOptionTests.cs` | 3 new or rewritten | red |
| 1, 5, 13, 16, 19, 20, 21 | plang `test/plan/permission-gate/` | 7 | sent to be built |

Shared fixture: `GateFixture.cs`.

Named changes: `ForGood()` / `ForTheRun()` (`PLang.Tests/Shared/Giving.cs`), to become the one form left after stage 3.
To come after the coder's `Authorize` commit: the tests that call `Authorize` themselves, and names that say `AuthGate`.
