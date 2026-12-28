# last-answer, tests v1

The rows are the architect's (`architect/plan/test.md`, 1-42). One test per row.

| Rows | Where |
|---|---|
| 1-9, 24, 25, 40 (plang) | `test/plan/last-answer/` |
| 10 | `schema/SchemaDataTests.cs`, S827 and S828 no longer skipped |
| 11-17, 22, 23, 42 | `event/EventDataTests.cs` |
| 18, 41 | `goal/CalledGoalDataTests.cs` |
| 19, 20 | `on/RecoveryDataTests.cs` |
| 21 | `channel/ChannelDataTests.cs` |
| 26-28 | `channel/StreamWriteTests.cs` |
| 29-34 | `builder/DataBuildTests.cs` |
| 35-39 | `permission/GateLookTests.cs` |

Tests that read `%message%` or `%where%` now read `%!data%` (channel tests in C# and plang).

Order: write, wait for the codeanalyzer's timing to end, compile and run, send the builder the goals, fill in "Today".
