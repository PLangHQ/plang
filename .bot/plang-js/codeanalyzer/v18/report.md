# codeanalyzer v18: plang.js stage 3a, coder's fixes to v17 (`0c1d1daa95`)

**Verdict: FAIL (small). Next: coder.** Both v17 findings are fixed. Two cases remain where "which button" is wrong or lost,
and one where the new restore overwrites the page. All three are narrow; the architect may prefer the backlog.

Judged `62ee17a884d3fce77fbe7febcf9d1fdfa2a92e5b`.

## Patterns
- **One question, one answer** (12): "what is sent of a form" has two answers, `Form.#query` (`FormData`) and `Form.#inputs`
  (a walk). v17's rule had to be written in both, and findings 1 and 2 are where they differ.

## Findings

### 1. major, rare (from stage 2a): an image button of a post form is never sent
`element/form/this.ts`, `#inputs`: `form.elements` leaves out `<input type=image>`, so the submitter is never met.
Probed, `<input type=image name=act value=delete>`, post: the data is `{x}` only, enabled or disabled. A get form sends
`act.x=15&act.y=15`, as the browser does. Two image buttons "save"/"delete" reach the server as neither.
**Fix (not tried):** `#inputs` takes an image submitter's entries too. What they are named in the dict (`act.x`/`act.y` as the
browser says, or `act`) is a choice: a dot in a key reads as a hop in plang. Test: post and get.

### 2. minor (this round): a disabled image button of a get form is sent in another shape
`#query` appends `name=value` when the button is disabled. Probed: `act=delete`, where the enabled one gives `act.x`, `act.y`.
Goes with finding 1: one place says what the pressed button's entries are, and both ask it.

### 3. minor (this round): the restore overwrites what the page set
`click/this.ts`, `release`: `finally { target.disabled = true }`. A before disables the button, and the page's own `submit`
(with `preventDefault`) or `invalid` listener sets `disabled = false` so the person can try again. Probed, both: the button
stays disabled. Before this commit it stayed enabled.
**Fix (not tried):** the enabling is needed only for a form the browser sends itself (plang's `#inputs` and `#query` take the
disabled button, and `requestSubmit` submits it). Don't touch a button of a form plang takes. A browser-sent form keeps this
edge: say it as a limit.

## v17's findings
| | |
|---|---|
| 1 disabled named button | fixed for `button` and `input type=submit`; image: findings 1, 2 |
| 2 selector unpinned | rows added; the coder reports nine parts taken away, each red (not re-mutated: the tester's) |
| new: label around textarea/select asked without end | fixed at the producer (what the click holds); pinned |

## Passes
| Pass | Result |
|---|---|
| 1a, 1b OBP and shape smells | **second answer** (`#query`/`#inputs`), findings 1, 2. No C# production code, no locked surface. Parked list: nothing applies |
| 2 simplification | clean; `area[href]` rightly gone |
| 3 readability | clean |
| 4 behaviour | findings 1 to 3 |
| 4.5 root cause | the disabled-button fix is written at each consumer, not once (finding 2) |
| 5 deletion | nothing new |

## Notes
- A click on a label's text asks a `before` around the control twice (label, then control). Two clicks in the browser too.

## Run
`HeldClickTests` 33/33. A throwaway Chromium probe, removed. Not run: the full gate (the coder's on `0c1d1daa95`, one known red
as root), bench (js only).
