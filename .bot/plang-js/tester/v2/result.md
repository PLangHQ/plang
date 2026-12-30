# tester v2: plang-js stage 1, PASS

Judged `c5449929f`. Machine: planghost.

## Runs
- **Gate (coder's, not re-run)** on `d247e357f`: Modules 7232 / 1 failed, Types 1311 / 0, Wire 799 / 0, Data 978 / 0, Generator 207 / 0, Runtime 1679 / 0; plang 567: 566 pass, 1 skipped. HEAD differs only in `.bot/`.
- The one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, is in the baseline. **No new red names.**
- **plang.js tests here:** 76, 72 pass, 4 skipped (signature branch). Repeated 10 more times: 10/10, the load average reaching 70.
- No plang tests are expected: stage 1 shows the developer nothing.

## Mutations (built `.js` under the Wire binary, restored after)
| Broken | Result |
|---|---|
| a written-back signature drops `expires` and `contracts` | all green |
| a type drops `strict` when written | all green |
| any object with a `value` is read as a record | all green |
| no secure-context refusal | all green |
| `dict.get` is case-sensitive | all green |
| a large number is written bare, not as text | 1 red (the 30-digit case only) |
| canary: a text is written with an extra character | 9 red |

The first six were applied together: only the one test above went red.

## Probe (temporary test, removed)
Browser-made values read right in plang: doubles with exponents, `2**60`, big integers, empty text, list and dict, nested lists, a dict shaped like a record, the browser's own errors. A signature with `expires` + `contracts`, and a `strict` type, come back unchanged. So the gaps above are missing tests, not bugs.

One mismatch: the browser makes a dict with a key `@schema`; plang refuses it.

## Findings (none blocking)
No confirmed false green. In `test-report.json`. Worth adding:
1. A signed layer with `expires` and `contracts` is written back the same (`ReadTests`). Without it a server's expiring signature can be broken unnoticed.
2. `browser.stop` with a dead pipe still ends Chromium. The two widened `catch` filters have no test (the coder said so too); `Stop` has 0 lines covered in the runs I measured.

The rest are small: `strict`, the record rule, the insecure page, `get`'s case, the text form of a large `long`, `WriteTests` lowercasing what it compares.

## Process
- `coder/baseline-failures.txt` is missing; the names are in `coder/v1/baseline-tests.md`.
- `coverage.json` covers only the changed C# files, from filtered runs. TypeScript is not instrumented.
