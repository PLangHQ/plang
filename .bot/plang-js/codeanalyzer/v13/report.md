# codeanalyzer v13: plang.js stage 3a after the tester's v13 (`09da469b48..a48cb4820e`)

**Verdict: PASS. Next: tester.** No findings.

## What changed since v12
Seven tests (coder v14) and the rename of `before` to `error` (v12's nit). No behaviour change, no C# production code, no locked surface.

## Rename
Whole: `Element.click`, `Element.clear`, `Form.submit`, `ErrorList.clear`, `screen/this.ts`. No `before` naming a list of errors is left in `app/screen`. No OBP smell on the diff.

## Deletion test: each guard broken in `js/plang/`, then restored
| # | Break | Red |
|---|---|---|
| 1 | a failed action no longer stops the moment | `AnErrorOfASubmit_StaysWhenItsEventsRunAfter(both)`, `AnActionThatFails_StopsTheRest_AndIsShown` |
| 2 | a throwing `before` no longer calls `stop()` | `AClicksBefore_ThatThrows_StopsWhatTheBrowserDoesItself` |
| 3 | `contains` to `===` | `AnErrorOfTheClickThatSubmits_...(mouse, ...)` and `AnErrorOfThePagesOwnCode_InTheClick_Stays(send)` |
| 4 | navigate's step check removed | `ANavigate_WithNoAddressAndNoStep_IsAnError_AndLoadsNothing` |
| 5 | any `when` accepted | `AnEvent_NeitherBeforeNorAfter_IsAnError_NamingIt` |
| 6 | `after` skipped on a failed moment | `After_RunsWhenTheMomentFailed` |
| 7 | `move` no longer drops an older load | `ANavigate_LetsNoPageAskedForBefore_ComeAfterIt` |

Batched as 1+3+4+7 and 2+5+6; each red test belongs to one break, and the rest of those classes stayed green. `git status` clean after.

## Not run
- The full gate: the coder's, on `f654c2779d` (one red, runs as root). Only docs since.
- Speed: js and its tests only.

## Open (not from this diff)
- Security v4 finding 4 (medium), by the coder's and security's account, not probed here: a server's `before click` that calls a goal does not stop a submit button, and a page's own `() => false` bound after it never runs. It passed security open; whether stage 3a merges with it is the architect's call.
- The test for 7 (and 6) pins behaviour the coder lists as open for the architect.
