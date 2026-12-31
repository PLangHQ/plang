# codeanalyzer v17: plang.js stage 3a, coder's fixes to v16 (`c3a51f8a64`)

**Verdict: FAIL. Next: coder.** v16's three findings are fixed. One wrong send remains on the same road: a `before` that
disables a named button.

Judged `830d230f26`.

## Patterns
- **The value answers** (8): an entry marked `@schema` goes through `Schema`, the one reader of layers. Right: one door.
- **One question, one answer, on the element** (12): what is sent of a form is `Form.#inputs`; finding 1 is there, not in `Click`.

## Findings

### 1. major: a button a `before` disabled is sent without its `name=value`
`js/plang/app/screen/element/form/this.ts`, `#inputs`: `input.matches(':disabled, …')` leaves out the submitter too.
`release` (`click/this.ts:54`) does submit, and the form arrives without saying which button was pressed.

Probed in Chromium, `<button name="act" value="delete">`, an async `before`:

| the before | what `/order` got |
|---|---|
| waits | `act: delete` |
| disables the button, waits | `{}` |

A form with "save" and "delete" buttons, guarded against a double click, reaches the server as neither, with no word said.
The browser's own submit carries the button's name and value, which is what the brief asks ("does it itself").
`ABeforeThatDisablesTheButton_StillSends` doesn't see it: its button has no name.

**Fix (not tried):** the submitter counts whatever its `disabled` says (a disabled button can't be clicked, so it was disabled
after the person asked): in `#inputs`, `if (input !== this.#submitter && input.matches(':disabled')) continue;`, keeping
`fieldset, object, output` out. `#query` (a form that gets) uses `new FormData(node, submitter)`, which drops it too (by
reading): it needs the same. Keeps the rule: any other disabled field stays unsent. Test: a named button, post and get.

### 2. minor: most of the selector is held by no test
`click/this.ts:25` narrowed to `'button, a[href]'`: `HeldClickTests` 17/17 green. `input`, `area[href]`, `label`, `summary`
can go. Probed, with the full selector: a redraw inside a label and inside a summary still toggles. `input` matters for
`<label><input type=submit></label>`, so that the input is taken and not the label. Two rows in
`AServersBeforeThatRedrawsTheInside` (label, summary) would hold it.

## v16's findings
| | |
|---|---|
| 1 hit node redrawn | fixed at the right level: the click holds what the browser acts on; `submits` goes by it too |
| 2 signed entry | fixed. C# refuses `@schema` as a dict key (`dict/this.cs:342`), so no dict of its own is taken for a layer |
| 3 four guards | pinned, seen red by the coder; not re-mutated |

## Passes
| Pass | Result |
|---|---|
| 1a, 1b OBP and shape smells | no finding. No C# production code, no locked surface. Parked list: nothing applies |
| 2 simplification | N1 |
| 3 readability | clean |
| 4 behaviour | findings 1, 2; N2 |
| 4.5 root cause | both fixes are at the producer (what the click holds, the one layer reader) |
| 5 deletion | finding 2 |

## Nits and notes (not blocking)
- **N1** `serializer/json.ts:10`: `new Schema()` per record entry makes a map and two readers for every row of a list;
  `property/list` and `wire/kind/plang` each hold one for their run. Not measured.
- **N2** (by reading) `before` that disables the whole `fieldset` or every input while it waits sends those fields unsent. That
  is what the page's code said; not asked for.
- For the architect, unchanged from the coder: C# reads no signed entry (`serializer/json.cs:86`), before 3b.

## Not run
The full gate (the coder's on `c3a51f8a64`, one known red as root). Bench (js only). The js suite whole: only
`HeldClickTests`. Probe and mutation reverted, `git status` clean before this report.
