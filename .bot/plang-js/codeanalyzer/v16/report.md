# codeanalyzer v16: plang.js stage 3a, held clicks and the server's events (`0b0bdfaebf`)

**Verdict: FAIL. Next: coder.** A held click is silently lost when its `before` redraws the button's inside.

Judged `76eedc0c52`.

## Patterns
- **A choice belongs on the element** (8): `Event.isAsk`, `repeats`, `stays` as virtuals with `ServerEvent` overriding is right.
- **One question, one answer, on the element** (12): `isNavigation` on the element, `Message` asking its asker, is right.
- **The value answers** (8): "the same actions" is compared as plang writes them. It holds because a Data's writing leaves
  signatures out.

## Findings

### 1. major, this round: `release()` drops the click when what was hit is gone, though the button is there
`js/plang/app/screen/click/this.ts:28` (`#hit`), `:49`.

`#hit` is the innermost node under the pointer. For `<button><span>send</span></button>` that is the span. A `before`
that writes the button's text ("checking…") takes the span off the page, `release` sees it disconnected, and does
nothing. The form is never sent and nothing says why. A link with markup inside it, left to the browser, is the same.

Probed in Chromium, a page's own async `before` on `#send`:

| the before does | requests |
|---|---|
| nothing | `/order` |
| `button.textContent = 'checking'` | **none** |

A server's `before` that answers `element replace #send` is the same road, by reading.

**Fix:** hold what the browser acts on, not what was hit: at construction, the nearest
`button, input, a, area, label, summary` of the hit, else the hit. `release` asks that one whether it is connected and
dispatches on it. A button that is itself gone still does nothing (`WhatIsGone_…` keeps the rule). Test: the probe above.

### 2. major, older (`d247e357fc`, stage 1; reached by 3a's `event`): a signed entry of a list is read as a dict
`js/plang/app/type/item/serializer/json.ts` `#isRecord`: `@schema` answers yes only for `data`. A `signature` layer in a
list or a dict is read as a plain dict. A property reads it right (`Schema`), a list entry does not.

Probed: an `event` whose action is a signed `call`. The click calls nothing, and the signature's fields are written
**over the page's body** (`{@schema: signature, type: ed25519, nonce: …, value: {goal: /seen}}`).

Decision 30 is that the server signs the call inside an event, and 3a says the signature "isn't checked", not that it
can't be there. No server sends one until 3b, and no test sends one. Not checked: how C# writes a nested signed Data.
**Fix:** `Entry` reads a record with any `@schema` through `Schema`. The comparison for "bound once" must keep leaving
signatures out (nonce and time differ at every send).

### 3. minor, this round: three guards no test pins
Each removed on the built js; all 253 js tests stayed green (two at a time).

| Removed | What it holds |
|---|---|
| `click/this.ts:42` `if (this.#event.defaultPrevented) return;` | a click the page's own code cancelled is not done again after an async `before`. Without it the form is **sent** (by reading) |
| `click/this.ts:53` the `requestSubmit` branch | probed: a `before` that disables the button while it waits. With the branch the form is sent, without it nothing is. So it is not the spare the coder took it for |
| `element/form/this.ts:21` `isNavigation` | security 7 for a form |
| `element/page/this.ts:26` `isNavigation` | security 7 for back and forward |

The first stops a send, so it is the one that matters.

## Passes
| Pass | Result |
|---|---|
| 1a, 1b OBP and shape smells | no finding beyond the above. No C#, no locked surface. Parked list: nothing applies |
| 2 simplification | nit N1 |
| 3 readability | the document `click` listener in `screen/this.ts` is at the edge of what reads in one go (`isPassed`, the reassigned `#click`); no change asked |
| 4 behaviour | findings 1, 2; notes N2, N3 |
| 4.5 root cause | security 5 and A2 are fixed at the list that holds events, not at each moment. Root-level |
| 5 deletion | finding 3 |

## Nits and notes (not blocking)
- **N1** `Link.isNavigation` and `Form.isNavigation` are the same line (`this.target === this.app.screen.page`).
- **N2** (by reading) a form without `plang-target` whose answer is only element writes is a "navigation" by
  `isNavigation`. If another answer only moves the address (a tab) before it returns, its writes are dropped though the
  same page stands.
- **N3** for the architect: a server's `after click` still runs when the click brought another page, and its own
  `element` lines then land on that new page (`location.href` and the start time are the new page's). It did so before
  this commit too; A2's "goes with its page" now reads as if it doesn't.

## Not run
Bench (js only). The full gate: the coder's on `0b0bdfaebf`, one known red (runs as root). Probes and mutations are
reverted and deleted; `git status` was clean before this report.
