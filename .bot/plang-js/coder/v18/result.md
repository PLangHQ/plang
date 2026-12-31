# coder v18: result

Commit: `0c1d1daa95`. js and its tests only; no C# production code and no `.pr` changed.

## Findings
| | What changed | Where |
|---|---|---|
| 1 | The button that submits is sent though a `before` disabled it: `#inputs` (post) and `#query` (get) take it. For a form the browser sends itself, `release` enables the button for the one `requestSubmit` call and disables it again | `screen/element/form/this.ts`, `screen/click/this.ts` |
| 2 | A test for each part of the selector. `area[href]` is gone: an area has no children, so it did nothing | `HeldClickTests`, `screen/click/this.ts` |

**Wider than the finding:** a `before submit` that disables the button lost its name and value too, with no held click.

**Found with 2:** a click on a `textarea` or `select` inside a `label` whose `before` waits asked the server again and again, without end. The click was held as the label's, and done again on the label it came back as the control's. This came with the held click (v16, v17). A click in a label's own control is now the control's, whatever kind of control it is.

## Tests
- Red on the old scripts: five rows of `AButtonABeforeDisabled_IsSentWithItsName`, and `AControlInALabel_AsksOnce` (textarea, select).
- Nine parts taken away one at a time, each turning exactly one test red: `input`, `select`, `textarea`, `label`, `summary`, the label's control, enabling the button, the button in `#query`, the button in `#inputs`.
- `PLang.Tests.Js`: 278, 0 failed, 2 skipped (P-384).

## Gate: `./dev.sh full` on `0c1d1daa95` (planghost)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 1012 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang | 601 | 0 | 1 |

The red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.

## Left as it is
- **N1:** not measured, so not changed.
- **N2:** a `before` that disables other inputs sends the form without them. The page's code said so.
- A click on a label is two clicks in the browser, the label's and its control's, so a `before` on the label runs twice. It does so without plang.js holding anything.

## For the architect
Unchanged: C# reads no signed entry of a list or dict, needed before 3b (`v17/result.md`); N2 and N3 there; `v16/result.md`.
