# tester v13: plang.js stage 3a

**Verdict: FAIL**, tests only. No wrong behaviour found.

## Run
- `PLang.Tests.Js` on `aa0e81c4a7`: 214, 212 pass, 2 skipped (P-384), 3 runs, no red.
- `EventTests`, `NavigateTests`, `BeforeAfterTests`, `ElementTests` 20 times: no red.
- Full run not repeated: the coder's gate is on `cfec287e11`, no code since. Machine pl-plang-js, loaded.
- No PLang tests: 3a has no module or action; they wait for 3b. No production C# changed, so no C# coverage.

## Findings
Each was a break in a copy of the built js that left all 214 green. The probe passes on the real code and fails on its break.

| # | | Break | What it lets through | Probe (`probes.cs.txt`) |
|---|---|---|---|---|
| 1 | major | `type/item/event/this.ts`: a failed action no longer stops the moment | a server's guard fails and the form is sent anyway. `AnErrorOfASubmit_StaysWhenItsEventsRunAfter(both)` has this case and never checks `/order` | `P_AFailingActionBeforeASubmit_StopsTheSubmit` |
| 2 | major | `event/on/this.ts`: a throwing `before` no longer calls `stop()` | a page's click guard throws and the browser goes on (checkbox toggles, submit button submits) | `P_AThrowingClickBefore_StopsTheBrowsersOwn` |
| 3 | minor | `screen/click/this.ts`: `contains(target)` to `===` | a button holding a span or icon loses its click's error at the submit (codeanalyzer v11's finding 1 again) | `P_AClickOnWhatIsInTheButton_KeepsItsError` |
| 4 | minor | `type/item/navigate/this.ts`: the step check removed whole | a navigate with no address and no step reloads the page, no error | `P_ANavigateWithNothing_IsAnError_AndReloadsNothing` |
| 5 | minor | `event/on/this.ts`: any `when` accepted | bound and never runs | `P_AWhenThereIsNone_IsAnError` |
| 6 | minor | `event/on/this.ts`: `after` skipped when the moment failed | a page's `after` (spinner off) stops running on failures | `P_After_RunsWhenTheMomentFailed` |
| 7 | minor | `screen/element/page/this.ts`: a navigate no longer drops an older load | an older answer lands on the new address. The coder lists this behaviour as open for the architect | `P_ANavigate_DropsAnOlderLoad` |

## Survived, not findings
- `navigate` without `goal.check()`: by reading, the browser's `pushState` refuses the same addresses (not probed).
- `show` leaving `plang-hidden`: the CSS needs both attributes.
- `focus` / `scroll` of each instead of one: which of many is left open by the test designer.
- `isLeft` ignoring a move: only matters for a page's own `pushState` after a navigate (not probed).

## Caught
Canary (62 red), `when` ignored, action not a list, a call with no input posting, `move` not noting the shown address, the move forgotten, a late `step`, `after` skipped on a stop, errors not stood again (both places), depth limit raised, the error not shown when `before` throws.

## Process
`coder/baseline-failures.txt` is missing. Nothing was red, so it changed nothing.
