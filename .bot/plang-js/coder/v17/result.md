# coder v17: result

Commit: `c3a51f8a64`. js and its tests only; no C# production code and no `.pr` changed.

## Findings
| | What changed | Where |
|---|---|---|
| 1 | `Click` holds the nearest button, input, link, label or summary around what was hit, else what was hit. `hold`, `release` and `submits` all go by it | `screen/click/this.ts` |
| 2 | An entry marked with `@schema` is read by `Schema`: a signed one is its value and holds its signature. An unknown mark is an error, no longer a dict | `type/item/serializer/json.ts` |
| 3 | Four tests, below | `HeldClickTests`, `LateTests` |

**Found with 1:** after such a redraw the submit would no longer have been known as the click's, and would have cleared what the `before` had just shown. The same change covers it, and the test asks it.

**Corrected from v16:** the `requestSubmit` branch is no spare. A button that a `before` disabled against a second click still sends the first, which the click done again would not.

## Tests
- Red on the old scripts: `ABeforeThatRedrawsTheButton_StillSends_AndKeepsWhatItShowed`, `AServersBeforeThatRedrawsTheInside_StillLetsItThrough` (button, link), `ASignedAction_Runs_AndSignedAgainIsBoundOnce`, `ASignedEntry_IsItsValue_HoldingItsSignature`.
- Red with its guard taken away: `AClickThePageCancelled_IsNotDoneAfterABeforeThatWaited`, `ABeforeThatDisablesTheButton_StillSends`, `WhileBackIsLoading_AnOlderPage_WritesAndBindsNothing(#post)`, `ForwardAgain_BeforeBackHasAnswered_WhatBackAskedForWritesNothing`.
- The signed action in the test holds a signature of another value: plang.js doesn't check one yet (decision 29).
- `PLang.Tests.Js`: 262, 0 failed, 2 skipped (P-384).

## Gate: `./dev.sh full` on `c3a51f8a64` (planghost, loaded)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 996 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang | 601 | 0 | 1 |

The red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.

## Left as it is
- **N1:** `Link` and `Form` answer `isNavigation` with the same line. One line twice; a shared base for it would be more than it saves.

## For the architect
- **Before 3b: C# reads no signed entry.** `PLang/app/type/item/serializer/json.cs:86` (`IsDataMarked`) takes `@schema: data` only, by reading. plang.js reads one now, so the two differ. How C# writes one was not looked at.
- **N2:** a link or form with no `plang-target` whose answer only writes to elements counts as going on to a page. If another answer moves the address first, its writes are dropped though the page stands.
- **N3:** a server's `after click` runs when the click brought another page, and its `element` lines land on that page.
- From before: `v16/result.md`.
