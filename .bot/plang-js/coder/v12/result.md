# coder v12: result

Commit: `4cb2b17bf8`. js and its tests only; no C# production code and no `.pr` changed.

## Findings
| | What changed | Where |
|---|---|---|
| 1 | Errors are cleared once, at the click or submit, on each element in the click's path that asks something (`isAsk`). An event's run clears nothing | `screen/element/this.ts`, `event/this.ts`, `event/on/this.ts`, `event/list/this.ts`, `screen/this.ts` |
| 2 | `Page.isPast(first)`, asked by `land`, `move` and an answer's `step` | `screen/element/page/this.ts`, `channel/answer/this.ts` |
| 3 | `Data.item()` answers the item or throws why it can't. `Item.isTruthy` as C#'s `IsTruthy`, asked for `replace` | `data/this.ts`, `type/item/*` |
| 4 | `submit` is on `FormOn`, a form's moments. Elsewhere it is `MomentNotFound` | `screen/element/form/on/this.ts` |
| 5, 6 | `around` is gone (`parent`); the comment says only what holds | |

**Comes with 2:** after the person goes back or forward, or a `navigate` moves the page, content of an answer asked for earlier no longer lands either. It is one answer for content and address.

## Tests
Six cases were red on the old scripts and are green now: `AnErrorOfASubmit_StaysWhenItsEventsRunAfter` (2), `ASubmit_OfWhatIsNoForm_IsAnError`, `ANavigate_ThatComesLate_MovesNothing` (2), `AValuesTruth_IsAsPlangSays`.
`AnErrorOfAClick_StaysUntilTheNextClickThere` was green before too: it keeps the rule the fix must not break.

## Gate: `./dev.sh full` on `4cb2b17bf8` (planghost, heavily loaded)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 939 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 1 | 6 |
| plang | 601 | 0 | 1 |

- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (Modules): known, the container runs as root.
- `ARunningTask_IsListedUnderItsActor_AndLeavesWhenItEnds_ItsVariableStillHoldingIt` (Runtime): new in this gate. The test starts a task that sleeps 1,000 ms and expects it still running at `TaskTests.cs:351`; the test took 1,489 ms under the load, so the task had ended. Green 6 of 6 run alone on the same binary, and in the gates on `86bb49ba7f`, `b4d32e67c` and `95f4d2bc3`. A race in the test, not touched here: the branch doesn't touch that file.

## The sweep's growth
Measured after the gate, at load 26 to 39 (planghost): the four stage 3a classes (41 tests) take 14.4 s alone, the whole Wire suite 78.6 s. The growth in question is 15.7 s, so the added browser tests are about its size. It was not measured with and without them on a quiet machine.

## Open for the architect
- `after` still runs after a refused or failed `before`.
- Is "an action failed" any error in its answer, or the last Data?
- The same `event` sent twice is bound twice.
- A signed call inside an event is no row, here or in C#.
- A form with a file stays the browser's, so its `submit` moment doesn't come.
- `document` members hidden by a named `<form>` or `<img>`.
