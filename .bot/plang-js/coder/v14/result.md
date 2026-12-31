# coder v14: result

Commit: `f654c2779d`. js (a rename only) and its tests; no C# production code and no `.pr` changed.

## The tester's seven, each red on its own break and green without it
| # | Test |
|---|---|
| 1 | `EventTests.AnErrorOfASubmit_StaysWhenItsEventsRunAfter` (both): asks also that `/order` was not sent |
| 2 | `BeforeAfterTests.AClicksBefore_ThatThrows_StopsWhatTheBrowserDoesItself` |
| 3 | `EventTests.AnErrorOfTheClickThatSubmits_StaysUntilTheNextSubmit` (mouse): the button holds a `<span>`, and that is what is pressed |
| 4 | `NavigateTests.ANavigate_WithNoAddressAndNoStep_IsAnError_AndLoadsNothing` |
| 5 | `EventTests.AnEvent_NeitherBeforeNorAfter_IsAnError_NamingIt` |
| 6 | `BeforeAfterTests.After_RunsWhenTheMomentFailed` |
| 7 | `NavigateTests.ANavigate_LetsNoPageAskedForBefore_ComeAfterIt` |

The three classes: 43 of 43 without a break.
6 and 7 pin what is there today and is open for the architect. If the answer is another, the test changes with it.

## The rename
`before` is `error` in `Element.click`, `Element.clear`, `Form.submit`, `ErrorList.clear` and `screen/this.ts`.

## Gate: `./dev.sh full` on `f654c2779d` (planghost, loaded)
| | total | failed | skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 953 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang | 601 | 0 | 1 |

The red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.

## Open for the architect
- Security's finding 4 (medium): a server's `before click` that calls a goal can't stop a submit button, and it also keeps a page's own `() => false` bound after it from running. `before submit` does stop it.
- Security's 5 and 6 (low): `../../security-report.json`.
- From before: the lists in `v12/result.md` and `v13/result.md`.
