# equal-and-empty — test-designer v2 (parts 2A, 3 and 2B)

**What this is:** a plain `%` in a text, what "equal" and "empty" mean, plang tests for modules that had none, and one
`assert.compare` in place of ten asserts. Tests only; no production code.

**Part 1 and 2A:** done and green. 2A's C# tests are in `PLang.Tests/Types/App/EqualEmptyTests/`.

**Part 3:** 20 plang tests under `test/plan/equal-and-empty/module/{http,timer,terminal,code,screen,module}/`, with
`server.py` (http), scripts (terminal), `TestProvider.dll` (code) and `frame.bin` (screen). Only
`ARequestToAServerHere` has been built (11 of 11 runs pass); plang-builder has the rest.
`module.add` is untested here (decision 45): no DLL outside plang compiles with an action. The fixture is kept as text in
`v2/module-add-fixture.md`. A remove that succeeds needs add; the plang test shows the shipped module's refusal.
`DownloadFile.test.goal2` (httpbin.org) is replaced by the download test.

**Part 2B:**
- C#: `PLang.Tests/Modules/App/Modules/assert/CompareTests.cs`, 49 cases. Row 13: every operator, one operand pair that
  holds and one that doesn't, as `if` and as `assert`. Row 14: the build refuses an assert of a written value. The module
  has `compare` and none of the ten. 48 red (no such action), 1 green (every operator has its rows).
- Plang: five tests under `module/assert/`, called from `start.goal` under `Part2B`. Unbuilt.

```
assert.compare(Left=%score%, Operator=">=", Right=0, Message="the score went below zero")
```

**Open for the architect:** row 14 covers Left's own truth and `isempty`/`isnotempty` on a written value (today's four
refusals). `compare(Left=true, Operator="==", Right=true)`, which `isTrue(true)` becomes under the plan's table, is not
pinned either way.

**Since `assert.compare` landed:** the 57 test goals that write an assert in formal (121 steps) and the C# tests that only
use one are on `assert.compare`. No built `.pr` of those 57 is new yet (plang-builder).

**Go with the ten:** `assert/AssertTests.cs` (its operand behaviours are now in `CompareTests` and
`CompareFailureTests`), and in `builder/DataBuildTests.cs` `AnAssertOfAValueWrittenInTheStep_IsRefused` and
`AnAssertOfAVariable_AndEqualsOfAWrittenValue_AreTaken`.

**Still on an old action, not in formal text** (they break when the ten go): `AfterActionPayloadTests`,
`AssertionErrorVariablesTests`, `FailureReportTests`, `RunActionTests`, `PlainReadTests`,
`SensitivePropertyFilterTests`, and four names in `OptionStopsTests`' list.
