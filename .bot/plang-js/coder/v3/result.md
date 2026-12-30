# plang.js stage 1, the auditor's round: result

**Finding 1, fixed in a00117b1b.** The `long` kind's text read takes `NumberStyles.Integer` (white space and sign) instead of a leading sign only. Test: `ATextWithSpaceAroundTheNumber_IsRead`, through `type.Create(text)`; the two `long` rows were red before, `int` and `decimal` green.

It also makes a `long` written as text in json read with white space around it, as `decimal` does.

**Not built,** outside the auditor's scope: tests for the two widened `catch` filters, the tester's list of missing tests, the compiler on Windows and macOS.

## Gate

`./dev.sh full` on a00117b1b (planghost): Modules 7232 / 1 failed, Types 1311 / 0, Wire 803 / 0, Data 978 / 0, Generator 207 / 0, Runtime 1679 / 0. plang tests: 567, 566 pass, 0 fail, 1 skipped.

- Red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
- What is committed after a00117b1b is `.bot/` only.
