# auditor v2: plang.js stage 1, FAIL (one small fix). Next: coder

Judged `c51b4dd41` against `origin/runtime2`, the parent. Machine: planghost. Replaces the earlier "blocked" report: the tester has now run.

**Coder's scope:** finding 1 only, one line and a test.

## Previous reviews
| Bot | | Why |
|---|---|---|
| codeanalyzer | partial | the fixes hold, but `long`'s new text read passed without a comparison with what `long` took before |
| tester | partial | the gaps it lists are real and not blocking; the new number tests read only json, so the value reader's path is untested |
| security | agree | nothing on the seams changes its two low findings |

## Findings
The pattern is 12 (one question, one answer, on the element): "which text is a number" is answered differently by each number kind.

### 1. `number/long` refuses text it read before: minor, foundation, pre-merge
- **Where:** `PLang/app/type/item/number/kind/long/this.cs:13`
- **Issue:** `Read` now branches on a String token and parses with `NumberStyles.AllowLeadingSign`. That branch is not only json: a value held as text is read through `format/value/reader.cs` (`type/item/source.cs`, `Read`), where the old `r.Long()` was `long.Parse`, which takes surrounding white space.
- **Seen:** `type.Create("42\n", context, "n")` with `number/long` succeeds with the parent's line and fails on HEAD: `failed to read %n% as number/long: the text is no long`. `int` still reads `"42\n"`, and `decimal` reads `" 1.5 "`.
- **Reach:** shown at the type's door only. `variable.set` (a `long` or a `list<long>`) and `file.read` with that type still read it. I found no developer step that fails.
- **Missed by:** codeanalyzer, tester.
- **Suggestion:** `NumberStyles.Integer` (white space and sign), and a test that reads `" 42\n"` through that door.

### Noted, no action
`decimal` through the same door now refuses `"1,234.5"`. Before, it read it, and by the same parse also read `"1,5"` as 15. Refusing is better; it is a change of behaviour, so it is said here.

## Deferred (not for this run)
- nit: the two widened `catch` filters (`browser/type/browser/this.cs:122`, `headless/this.cs:217`) have no test (codeanalyzer and tester said so too).
- nit, stage 2: `plang.js.targets` makes a first build of the console fetch the compiler, and only `linux-x64` has run. Windows and macOS are unrun.

## Checked across the seams, holding
- `cdp` now throws `AppException`: both `start` paths catch it first and kill Chromium (`headless/this.cs:80`, `screen/this.cs:206`), so nothing is left running.
- Entries in a list or dict: plang.js and plang's reader tell a record from a dict by the same rule.
- The signing bytes: the browser's claim matches `ToSigningBytes` for what the browser signs. plang accepting the whole signature waits on the signature branch (4 tests skipped, as planned).
- `dev.sh`: a change in `js/plang` or `plang.js.targets` runs the Wire suite.
- Locked core: no member added. Writing large numbers is rightly left out (stage 3).

## Tests
- Wire binary on HEAD: 799 total, 790 pass, 0 fail, 9 skipped.
- A temporary probe test for finding 1, removed. **Mutation:** the text branch of the two number kinds was taken out with Edit, then restored from HEAD; nothing committed.
- The full gate was not run again: the coder's on `d247e357f` covers this code.
