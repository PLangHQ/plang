# tester v10: plang.js stage 2a after the auditor, PASS

Judged `2606f25e8` (code `b4d32e67c`), on planghost.

## Runs
- Full gate: the coder's on `b4d32e67c`, not run again (only `.bot/` and `Tools/Bench/record.md` changed since). C# 13154: 13119 passed, 1 failed, 34 skipped. plang 601: 600 passed, 1 skipped. The red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, is in the baseline.
- `PLang.Tests.Js`: 160 tests, 158 passed, 2 skipped (P-384). Clean 5 times over, load 5 to 14. A further 4 repeats were cut by my background time limit, not by a failure.
- Process: there is still no `coder/baseline-failures.txt`. Compared with `coder/v1/baseline-tests.md`.
- No C# production change in this round and no new plang action: no C# coverage figure, no `.goal` test to ask for.

## Mutants (built `.js` beside Wire's binary, restored after)

Guarded, each broken and red:

| Broken | Red |
|---|---|
| the final line of an answer dropped (A4) | `ALastLine_...` |
| the click's, then the submit's, `defaultPrevented` (A4) | `WhatThePagePrevents_IsNotSent`, each |
| a goal call with no input sends an empty dict (A5) | `ACallOfAGoal_WithNoInput_IsAGet` |
| this-site check moved behind the signing (A3) | `AnAddressThatIsNotThisSites_...`, all 3 rows |
| `child.id` for the attribute (A2) | `AForm_IsWrittenTo_...` |
| `node.after` for the prototype's (A1) | `AnInputsName_...(after)` |
| `&` not escaped in the signed bytes | `TheSignature_IsItsKeys_...`, both |
| two values under a signature taken | `ASignatureOverTwoValues_IsRefused` |
| `contract ?? null` in the signed bytes | `Plang_AcceptsTheBrowsersSignature(False)` |
| the section left on the sent address | `APageAskedForAtASection_...` |

Survived:

| Broken | What would ship unseen |
|---|---|
| `replaceChildren`, `prepend`, `before`, `closest` called on the node, not off the prototype | a form with an input of that name is written to wrongly, or a click on it throws |

## Finding (minor, not blocking)
A1's rule is pinned for `matches`, `getAttribute`, `elements`, `after`, `isConnected`, `append`, `querySelector`, `replaceWith`, not for the other four. `before` is the one a real form is likely to have (a date filter). The code is right today (by reading).
Test: in `AForm_IsWrittenTo_...`, name inputs `before`, `prepend`, `replaceChildren` too, and write to the form with those verbs and `replace`.

## Earlier holes
v8's 1, 2 and 3 (`preventDefault`, last line, a click on a `<span>` in a link) are closed. 4 to 8 (`on.submit.after`, textarea, decimal, multiple select, a GET form's button name, `NotPlang`, `altKey`) were not in this brief and, by reading the diff, still have no test.

## Also
- `AnAddressThatIsNotThisSites_...` counts signatures and requests, and `AnInputsName_...` checks what arrived: both assert the intent, not only an ok.
- The plang.js tests take about 50 s alone; on the shared machine the repeats took much longer.
