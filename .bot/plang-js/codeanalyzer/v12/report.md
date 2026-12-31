# codeanalyzer v12: plang.js stage 3a after v11 (`5926263ef0..cfec287e11`)

**Verdict: PASS. Next: tester.** Both of v11's findings are fixed. No new lasting or wrong behaviour found.

## Checked
- `EventTests`: 19 of 19 green. With `js/plang/` put back to `5926263ef0`: 7 red (mouse on form and body, Enter, the page's own code twice, error on body and on html). Restored, nothing committed.
- v11 1: `Click` notes the errors as the click comes in; its submit takes only those. The next `requestSubmit` takes all (tested).
- v11 2: `isInPage` answers both where an error stands and whether any ask takes it. `body` stays a plain element for a write.
- The other `clear()` callers (popstate, script calls) still take all. `Script` without its own `beside` still lands on the page, which prepends.
- OBP smells on the diff: one, the nit below. No C# production change, no locked surface.
- Gate: the coder's, on `cfec287e11`, one red (runs as root). Not rerun. Speed: not measured (js and its tests only).

## Nit (creative name)
`before`, in `screen/element/this.ts` (`click`, `clear`), `screen/element/form/this.ts` (`submit`) and `screen/error/list/this.ts` (`clear`), is a list of errors named for when it was taken. In `element/this.ts` it also shadows the DOM `before` destructured at the top of the file, and it reads like an event's `before`. `error`, as `Click.error` already says, fits. A rename for the coder's next commit on the branch.

## Edges, by reading, not probed
- A page's click handler that calls `requestSubmit()` itself: the submit empties `#click` before plang's document handler reads it, so that handler clears every error (`screen/this.ts`, `this.#click?.error`). It needs a submit error shown between the two and a click event on the form.
- The coder's own: a page's handler on a submit button that clicks another element makes the submit an ask of its own.

Both need page code that drives other clicks or submits from inside a click. Neither leaves an error that the next ask doesn't take.

## Still open for the architect
As v11 and the coder's v13 `result.md` list them.
