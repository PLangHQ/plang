# codeanalyzer v10: plang.js stage 3a (`112f044382..86bb49ba7f`, judged at `07f205a904`)

**Verdict: FAIL. Next: coder.** Two silent failures, both confirmed in Chromium with a throwaway test (removed; no source changed).

## Findings, by pattern

### 12: one question, one answer, on the element

**1. Major: a server event's run clears errors as if the person had asked.**
`js/plang/app/type/item/event/this.ts:36` calls `element.clear()`, documented as "The person asks from this element".
A moment runs several events and the element's own request inside one act of the person, so a later run wipes what an earlier part showed.
- Form whose POST answers an error: the error shows. The same form with a server `event` `when: after` on `submit`: **no error on the page**.
- A `before` event whose action fails, plus an `after` event: the form is not sent, the failure's error is **removed**, and the `after` actions run. The person sees the after's writes and no reason why nothing was sent.
- By reading: two `after` events, the first fails; the second removes its error. A link with a click `after` loses the link's own error the same way.

Root: "the person asked" is said by each event run; it happens once, in the click or submit.
The rule a fix must keep: an error shown during one click or submit survives until the person's next one, and a new click on a button with an event still takes that button's old errors (not: any click anywhere wipes the page's errors).
Tests: the two cases above.

**2. Major: a late `navigate` moves the address under a page it doesn't belong to.**
`channel/answer/this.ts:53-57` moves with no question; `screen/element/page/this.ts:40` asks "has the person gone on?" only for content.
Click `/slow`, click `/fast` (shown), then `/slow`'s `navigate "/cart"` arrives: path is `/cart`, body is still the fast page.
A reload or back then shows something else than what the person sees. By reading, a late `step` moves history the same way.
Fix: the page answers that question once, asked by `land` and by `move`/`history.go`. It must still allow a navigate from an answer whose page is the one shown.

**3. Minor: "what an entry says, or why it can't" is written three times.**
`Dict.word` (`type/item/dict/this.ts:41`), `Event.#action` (`type/item/event/this.ts:26-32`), `Navigate.#said` (`type/item/navigate/this.ts:43`) each do value, check error, check null.
The Data (or the property list) should answer it once. In the same line, `navigate/this.ts:31` compares a bool by its letters (`=== 'true'`): ask the value.

### Nits
4. `screen/element/on/this.ts:17`: `submit` is a moment of every element, so an `event` on `submit` of a button binds and never runs, with no word said.
5. `screen/element/this.ts:146`: `around` is the parent: name it `parent`.
6. `PLang.Tests/Wire/js/plang/ElementTests.cs:80`: the comment tells history ("what 2a sent as..."). Say only: a call says a goal.

## Checked, no finding
- Depth limit and the "no more calls once too deep" flag; `navigate` to another origin or protocol; a click's synchronous `false` up the parents; a failing error-`before`; events going with their element.
- OBP smells on the new types (`element`, `call`, `event`, `navigate`, `Answer`, `On<T>`): no registry type-switch, no naked public collection, no verb+noun. No C# production change, no locked surface.

## Tests and speed
- `ElementTests` run here: green. I did not rerun the full gate (coder's, on `86bb49ba7f`: one known red).
- Speed: not re-measured (load 25 to 36). The coder's row has the C# sweep at **145.7 s against 130.0 s** (v8 row, same machine), outside the ±7 s band; `plang --test` is level.
  The added browser tests are the likely part, but nothing on the branch says so: the coder should say what the sweep's growth is. Single rows on this machine have moved by 13 s between runs.

## For the architect
- After a refused or failed `before`, `after` still runs (as in 2a). With server events that means `after` actions run for a submit that never happened. Intended?
- An event's `call` whose answer has an error line and then a success line counts as success: the next actions run (confirmed). Is "failed" any error, or the last Data?
- The coder's own: the same `event` sent twice is bound twice.
