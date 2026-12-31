# codeanalyzer v11: plang.js stage 3a after the fixes (`5c7b2f185d..5926263ef0`)

**Verdict: FAIL. Next: coder.** v10's findings 2 to 6 are fixed. Finding 1 is fixed for a script's click only. One more lasting error, from this stage, turned up. Both confirmed in Chromium with a throwaway test (removed; no source changed). I missed both in v10.

## Findings, by pattern

### 12: one question, one answer, on the element

**1. Major: a real click on a submit button still loses the click's error.**
`screen/element/form/this.ts` `submit()` calls `this.clear()`. A click on a submit button is one act with two moments, and each clears.
Server `event` `on: click`, `when: after` on the form, with an action that fails; then a submit:

| how | error after |
|---|---|
| `el.click()` from script | shown |
| real mouse click | shown, then removed |
| Enter in an input | shown, then removed |

By the same `covers` (page), one from a `body` event goes too. A page's own `click` handler on the form that throws is the same, by reading.
Why the tests are green: `Page.Click` is `el.click()`. With a person's input the browser runs the click's events between the listener and the submit; from a script it doesn't.
Root: "the person asked" is said by the click and again by the submit it causes.
A fix must keep: the next submit (Enter and `requestSubmit()` too) still takes the last one's errors.
Test: needs real input (`Input.dispatchMouseEvent` / `Input.dispatchKeyEvent` on `Page`), or it passes without the fix.

**2. An error whose asker is `<body>` is never cleared.**
`screen/element/selector/this.ts` `named` and `element/this.ts` `#path` make `body` a plain `Element`, not the page, so its error is put *after* `<body>`, in `<html>`.
`ErrorList.keep()` only drops errors from the list and counts on the page turn to take them off the screen. Outside `<body>` nothing does.
Server `event` on `body` that fails, then `app.goal['/other'].call()`: the error is still there on `/other`; the next failure stands beside it (2 errors). It stays until a reload.
By reading: an event on `html` can't show its error at all (`after()` on the root element throws inside `fail`, twice).
A fix must keep: an `element` `replace` on `body` still writes its content, and turns no page. So it is where the error stands that changes, not which class `body` is for a write.
Test: the case above.

## v10's findings
| | |
|---|---|
| 1 errors wiped by an event's run | event runs clear nothing now; the submit path is finding 1 above |
| 2 late `navigate` / `step` | fixed, one answer: `Page.isPast` |
| 3 "what an entry says" three times | fixed: `Data.item()`; `isTruthy` matches C# for the types JS has |
| 4 `submit` on every element | fixed: `FormOn` |
| 5, 6 `around`, the comment | fixed |

## Nit
`element/this.ts` `click()`: the `reduceRight` lambda names its accumulator `work`, shadowing the `work` it starts from. `next` reads better.

## Checked
- OBP smells on the diff: no new middleman, verb+noun, naked collection or type switch. No C# production change, no locked surface.
- Gate: coder's on `4cb2b17bf8`, two reds (root; a timing race in `TaskTests`). Not rerun.
- Speed: not re-measured. The diff is JS and its tests; the coder's account of the C# sweep's growth (14.4 s of new browser tests against 15.7 s) is plausible, not measured with and without.

## For the architect
- **A `before` click event that calls a goal can't stop a submit.** Confirmed with a real click: `/check` answers an error, `/order` is posted anyway. The coder named it (v11 "A click's `false`"). `before submit` does stop it. Say so where events are described, or have plang hold the submit.
- A `navigate` now also drops the content of any page load the person asked for earlier. A page's own timer or poll whose answer says `navigate replace` would silently drop a slow link.
- An event bound by a click's answer on something around the clicked link (`body`) runs `after` for that same click.
- Still open from v10: `after` runs after a refused `before`; is "failed" any error or the last Data.
