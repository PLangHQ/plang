# coder v16: result

Commit: `0b0bdfaebf`. js and its tests only; no C# production code and no `.pr` changed.

## Done
| | What | Where |
|---|---|---|
| Tester 1 to 4 | Four tests (five cases), green on the code as it was | `LateTests` |
| Security 4 | `Click.hold()` takes the browser's action back at once when a before waits; `release()` does it when all have passed: `requestSubmit` for a submit button, else the same click again, which the browser alone sees | `screen/click/this.ts`, `screen/this.ts` |
| Security 5 | A binding that repeats one that is there takes its place: same element, moment, `when` and actions, compared as plang writes them. The page's own are all kept | `event/server/this.ts` (new), `event/list/this.ts` |
| A2 | `EventList.keep`: when the page turns, the server's events go, but for those that came in the same answer as the new page | the same, `screen/element/page/this.ts` |
| Security 7 | `Page.shows` says no for a link's, a form's or back's answer that is past. What a script or an event asks is no navigation | `screen/element/page/this.ts`, `channel/*` |

## Choices worth a look
- **What "may wait" is.** Not looked up beforehand: a page's own before can be async too, and nothing says so until it runs. A click where nothing waits is left to the browser as before (pinned).
- **The click done again** reaches no code of the page but a listener on `window`, in its capture phase, put there before plang.js.
- **What was clicked is gone** when the befores are through: nothing is done.
- **An `after` still runs** when its click brought another page, though its binding is gone by then. The click was on its page.
- Found on the way, fixed: a page's code that clicks another element inside a click made plang take the one for the other, and the outer one would not have been held. This was the gap left in v13.

## Limits
- **A3, as the brief says:** a `before submit` on a form that stays the browser's (a file input, `rel="external"`, another site) doesn't run, and the form is sent. A `before click` on its button does hold it now.
- A click done again is not a person's own to the browser. It allows a file chooser or a new window only a few seconds after the real click, so a slow before can lose those. Not probed.
- **Security 7's own sketch** (click b, then c, and b arrives first): b is not past until c is shown, so b is shown with its events, and c then takes both away. What 7 stops is an answer the person has gone back from, or whose address was left.
- Code of the page that calls `preventDefault` after plang.js has handled a click that waits comes too late.

## Tests
- Red on the old scripts: 19 cases, `HeldClickTests` 11 of 12, `EventTests` 7, `LateTests` 1.
- Each of eight new guards taken away in a copy of the built js turned a test red. The `requestSubmit` branch was not among them: without it the click done again should submit too, so it is there because the brief says it.
- `PLang.Tests.Js`: 253, 0 failed, 2 skipped (P-384).

## Gate: `./dev.sh full` on `0b0bdfaebf` (planghost, loaded)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 987 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang | 601 | 0 | 1 |

The red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root. It stands in `coder/baseline-failures.txt` now.

## Still open for the architect
- `call` and `error` of an answer whose page is gone: the call is sent, the error is shown on the page that is there.
- `after` runs after a refused or failed `before`.
- Is an action failed by any error in its answer, or by its last Data?
