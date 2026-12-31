# auditor v3: plang.js stage 1, PASS. Next: docs

Judged `1202c37b7` against `origin/runtime2` (`bd90c71a3`), the parent. Machine: planghost.

**Docs' scope:** plang.js stage 1 (`js/plang`, `plang.js.targets`): what it reads, writes and signs, and how it is built.

## Previous reviews
| Bot | | Why |
|---|---|---|
| tester v3 | agree | the deletion test and the comparison with the parent's parse cover the fix |
| codeanalyzer v2 | partial | the fixes hold; the bench's `build` part was left owed, measured here |
| security v1 | agree | the fix adds no door from outside |

Codeanalyzer and security did not run on v3. The change since their passes is one line of number parsing and its test.

## v2's finding: closed
`number/kind/long/this.cs:13` reads with `NumberStyles.Integer` and the invariant culture, which is what the parent's `long.Parse(text, InvariantCulture)` took. The test reads through `type.Create`; the tester saw its two `long` rows red without the fix.

Pattern 12 (one question, one answer): `int`, `long` and `decimal` all read a number with white space around it.

## Findings
None new.

## Bench, `build` part
Clean 25.8 s, incremental 6.8 s, at load 2.96. This is the first planghost row with build times, and the parent was not built for one, so the row says nothing about growth. What the branch adds to a build is timed directly below.

The clean number may not hold the TypeScript compile: `dotnet msbuild -t:Clean` does not remove `<OutDir>/js/plang`, so the target can be up to date. Timed alone, the compile is 0.13 s (three runs). The compiler's download happens once per checkout and is not timed.

## Deferred, not blocking
- Two widened `catch` filters have no test (`browser/type/browser/this.cs:122`, `headless/this.cs:217`).
- The tester's gaps (`../../test-report.json`).
- Only `linux-x64` has built the compiler step; Windows and macOS are unrun.
- A publish does not carry `js/plang`: already in the plan for stage 2.
- Four browser tests stay skipped until the signature branch.

## Tests
- `NumberSerializerTests`: 27 / 0, run here.
- The full gate was not run again: the coder's on `a00117b1b` is the same code. Its one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, is in the baseline.
