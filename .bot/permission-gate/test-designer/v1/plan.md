# permission-gate: tests for rows 1 to 23 (v1)

From `architect/plan/test.md`, `plan/start.md` and `schema/security/v10/result.md`.

C#, `PLang.Tests/Modules/App/Modules/permission/`:
- `GateEventTests`: 2 to 7, 8, 9, 10, 11, 12. Real goals, a sub app against its maker's folder, judged on the disk.
- `GateStaysTests`: 13, 13b to 13f.
- `GateListingTests`: 14, 15, 17, 18, with a disk of the test's own that refuses one folder (`context.Filesystem`).
- `GiveAlwaysTests` and `GiveOptionTests`: 22, 23.
- Named changes: every give with `Run=true` drops the option; a give for good says `Always=true`. Asserts unchanged.

Plang, in words, `test/plan/permission-gate/` with `start.goal`: 1, 5, 13, 15, 16, 19, 20, 21.

Rows 8, 10, 11, 12, 14 are run on today's code and the result written in test.md's "Today". Row 9 red: stop and tell.
