# coder v13: result

Commit: `cfec287e11`. js and its tests only; no C# production code and no `.pr` changed.

## Findings
| | What changed | Where |
|---|---|---|
| 1 | `Click` holds the errors on the screen when the click came, before any code of the page ran on it. The click and the submit it causes clear only those | `screen/click/this.ts` (new), `screen/this.ts`, `screen/element/this.ts`, `form/this.ts`, `screen/error/list/this.ts` |
| 2 | `Element.isInPage` says where an error stands, and which errors any ask takes (`covers`). For `body`, `html`, the head and what is gone, that is the page. `Script` needs no `beside` of its own any more | `screen/element/this.ts`, `screen/error/list/this.ts`, `script/this.ts` |
| 3 | The lambda says `next` | `screen/element/this.ts` |

**Found on the way, same root:** an error the page's own click handler shows (a plain `addEventListener`) was taken by plang's click, and by the submit. The click's errors are therefore noted as the click comes in, not when plang handles it.

**New names:** `Click` (`target`, `error`, `submits`), `Element.isInPage`, `ErrorList.list`, parameter `before`.

## Tests
`Page.Press` (mouse) and `Page.Enter` (key) are real input over DevTools.
- Red on the old scripts, five cases: `AnErrorOfTheClickThatSubmits_StaysUntilTheNextSubmit` (mouse on the form, mouse on body, Enter) and `AnErrorOfThePagesOwnElements_StandsOnThePage_AndGoesWithIt` (body, html). Its `el.click()` case was green before.
- `AnErrorOfThePagesOwnCode_InTheClick_Stays` (2) was written with its fix. Red with the errors noted late.
- `AnErrorOfASubmit_GoesAtTheNext_ThatNamesTheSameButton` keeps a rule. Red when a click isn't used up by its submit.

## Gate: `./dev.sh full` on `cfec287e11` (planghost, loaded)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 948 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang | 601 | 0 | 1 |

The red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root. The `TaskTests` race of the last gate is green.

## Left as it is
A page's click handler on a submit button that itself clicks another element: the submit then counts as an ask of its own, and takes the click's errors.

## Open for the architect
From this review: a `before` click that has to be waited for can't stop a submit (`before submit` does); a `navigate` drops the content of any page load asked for earlier; an event a click's answer binds around the clicked link runs `after` for that click. From before: the list in `v12/result.md`.
