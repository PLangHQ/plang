# coder v15: result

Commit: `c9fcfa9314`. js and its tests only; no C# production code and no `.pr` changed.

## A1
| | Where |
|---|---|
| `Page.shows(first)`: is what is shown the page `first` was asked on, or the one it brought | `screen/element/page/this.ts` |
| `Answer.isGone` asks it; `Answer.drop()` / `isDropped`: the page it brought was dropped, so the rest of it goes too | `channel/answer/this.ts` |
| Asked by every write to a selector (an `element`, and content under a `plang-target`), by `event`, and by `navigate` with an address or a step | `screen/element/selector/this.ts`, `type/item/event/this.ts`, `channel/answer/this.ts` |

**Why not `isPast` alone, as suggested.** Click a slow link to B, then "add" on A; B comes, then the rest of add's answer. It was asked after B, so `isPast` lets it through, and it wrote on B. A `navigate` in it moved B's address. The other way, a `navigate` that changes only the address would have dropped writes to a page that still stands. With `isPast` in its place, five of the eight new tests are red.

**Comes with it:**
- An `element` or `event` of a gone page says no error on the next page either (`#price names no element`).
- A page loaded again at the same address is another page: a write asked for on the one before is dropped.
- An answer the person asked for last still takes the page's place, at the address its `navigate` says, though another page came between.

## Tests: `LateTests` (8)
- Red on the old scripts: `ThePageBefore_WritesAndBindsNothing_OnTheNext` (the auditor's probe) and `WhatWasAskedOnThePageBefore_AfterTheLinkToTheNext_TouchesNothingThere` (content, element, navigate, step).
- `WhatComesAfterAPageThatWasDropped_WritesNothing`: its first setup was wrong, so it was not seen red on the old scripts as it stands now. It is red without `drop()` and without the selector's check.
- `AWrite_StillLands_WhenOnlyTheAddressHasMoved` and `APageAskedForAfterTheNext_ComesInItsPlace_AtTheAddressItNavigatesTo` keep what worked.
- Each of the six guards taken away in a copy of the built js turned a test red.

## Gate: `./dev.sh full` on `c9fcfa9314` (planghost, loaded)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 961 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang | 601 | 0 | 1 |

The red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.

## Open for the architect
- **`call` and `error` of an answer whose page is gone.** Now: the call is sent, and what it answers writes nothing on the next page; an error is shown on the page that is there.
- A2: an event on `body` or `html` outlives the page that bound it, and is bound once more at each visit.
- A3: a `before submit` on a form that stays the browser's never runs, and nothing says so.
- Security's 4: a `before click` that waits can't stop a submit button. The auditor wants it settled before 3b.
- From before: the lists in `v12`, `v13` and `v14/result.md`.
