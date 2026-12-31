# codeanalyzer v14: plang.js stage 3a, the late answer (`c9fcfa9314`)

**Verdict: PASS. Next: tester.**

A1 is fixed: an `element`, content under `plang-target`, an `event` and a `navigate` of an answer whose page is gone do
nothing on the next one.

## Patterns
- **A choice belongs on the element** (pattern 2/8): "is what is shown what this answer is about?" is asked of the page
  (`Page.shows`), which is the one that knows. `Answer.isGone` puts it to the steering verbs.
- **One question, one answer** (pattern 12): `isPast` and `shows` look alike and are two questions: whether the person has
  gone on (a page or address may take its place), and whether the DOM is the answer's (writes and bindings). `step` rightly
  asks both.

## Passes
| Pass | Result |
|---|---|
| 1a, 1b OBP and shape smells | no finding. No C#, no locked surface |
| 2, 3 simplification, readability | one nit (N1) |
| 4 behaviour | no new wrong write found; one edge (N2) |
| 4.5 root cause | the producer of the fault (no one asked whose page it is) is changed, not each symptom. `call` and `error` pass, as left open for the architect |
| 5 deletion | two mutations of mine, both red |

## Deletion test
`LateTests`, 11 of 11 green on the reverted tree. Each broken, then reverted:

| Mutation in `channel/answer/this.ts` | Red |
|---|---|
| `isLeft` as before the fix (a recorded address counts as left) | `APageAskedForAfterTheNext_ComesInItsPlace_…` |
| `#address` set only after the gone check | the same |

I did not repeat the coder's six guard removals, or the claim that `isPast` alone turns five tests red.

## Nits (not blocking)
- **N1** `channel/answer/this.ts:75-77`: `step`'s summary says "unless the person has gone on"; it now also does nothing when
  the page is gone.
- **N2** `page/this.ts:72` (by reading, not probed): a `navigate` with `replace` that arrives while another page is shown,
  followed by its own page, is pushed, not replaced: `#turn` always pushes. It takes a link to B, then an ask on A whose
  answer both replaces and brings a page, with B arriving first. Keeping the pushed entry is defensible; nothing says which
  is meant.

## Still open for the architect (not from this commit's changes)
- `call` and `error` of a gone answer: the call is sent, the error shows on the page that is there.
- A2 (an event on `body` outlives its page), A3 (a `before submit` on a browser's form never runs), security 4.

## Not run
Bench (the diff is js only). The full gate: the coder's on `c9fcfa9314`, one known red (runs as root).
