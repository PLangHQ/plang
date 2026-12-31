# tester v14: plang.js stage 3a

**Verdict: PASS** on `ea95049e34`. v13's seven findings are closed. No new findings.

## Run (planghost, 8 cores, container pl-plang-js)
- `PLang.Tests.Js`: 219, 217 pass, 2 skipped (P-384).
- `EventTests`, `NavigateTests`, `BeforeAfterTests` 20 times: 43 of 43 each time.
- Coder's gate on `f654c2779d` (no code since): one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, which fails because the container runs as root. This branch's change since v13 does not touch it. plang 601, 0 failed.

## Each break of v13, on the built js
| # | Break | Red now |
|---|---|---|
| 1 | a failed action no longer stops the moment | `AnErrorOfASubmit_StaysWhenItsEventsRunAfter(both, explode)` |
| 2 | a throwing `before` no longer calls `stop()` | `AClicksBefore_ThatThrows_StopsWhatTheBrowserDoesItself` |
| 3 | `contains(target)` to `===` | `AnErrorOfTheClickThatSubmits_…(mouse)`, both, and `AnErrorOfThePagesOwnCode_InTheClick_Stays(send)` |
| 4 | the step check removed | `ANavigate_WithNoAddressAndNoStep_…` |
| 5 | any `when` accepted | `AnEvent_NeitherBeforeNorAfter_…` |
| 6 | `after` skipped when the moment failed | `After_RunsWhenTheMomentFailed` |
| 7 | a navigate no longer drops an older load | `ANavigate_LetsNoPageAskedForBefore_ComeAfterIt` |

The rename (`before` to `error`) changes no behaviour.

## Not mine to close
- Security's finding 4 (medium) is still open, for the architect.
- Tests 6 and 7 pin behaviour the coder lists as open for the architect.

## Process
`coder/baseline-failures.txt` is still missing.
