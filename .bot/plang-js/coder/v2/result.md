# plang.js stage 1, round 1 fixes: result

## Question for the architect, maybe Ingi: a browser whose database doesn't answer

The user's key is kept in IndexedDB, and the public key is who they are. When the database is there but silent for 3 s, or its open fails:

- **(a), built:** the signing fails with `StoreUnavailable` (503). The opening goes on, so a late answer serves the next signing with the same key.
- **(b), as it was:** a new key is made for as long as the page is open. The user is somebody else, with no error.

What (a) costs: v0.1's `KeyStore.ts` says some locked-down browsers "simply never call back", and teachers on managed machines hit that. Under (a) they can't sign at all; under (b) they sign with a new key at each load. A browser that refuses outright (`open` throws) signs with a key in memory under both. Going back to (b) is a change in `store/this.ts` only.

**(c), not built:** a mark in `localStorage` that a key was made here. No mark: sign with a key in memory. A mark: fail as in (a). It serves both, but `ThePrivateKey_CanNotBeReadOut` says nothing is kept in web storage, so it needs a yes.

Still open from v1: the large number written as text (`v1/result.md`).

## The review's findings

| # | What was done | Test, red before |
|---|---|---|
| 1 | A property is read by the data reader and written as its record; a bare null is not there | `ANullProperty_IsANull_BothWays`, `ABareNullProperty_IsNotThere` |
| 2 | (a), above | `ADatabaseThatAnswersLate_…`, `ADatabaseThatFailsToOpen_…` |
| 3 | `add` keeps the first with no database too, also when two add at once | `WhatIsAddedFirst_IsKept` (three browsers; the one with a working database was green) |
| 4 | The sources' names are written to `obj/…/plangjs.list` when they change, an input of the target | `ASourceThatIsGone_TakesItsBuiltFileWithIt` |
| 5 | "itself when it is one" is `TypeList.create`'s; `Null` and `Error` no longer pass values through | `AValueThatIsAlreadyPlangs_IsItself_AndNoNull` |
| 6 | `Error` takes everything at birth, readonly | covered by the gap test below |
| 7 | `isKept` is gone, `at` is `reader` | |
| 8 | `cdp` throws `AppException` with the pipe's error | `ARequestThePipeCanNotTake_CarriesThePipesError` (not run before the fix) |

**Finding 8 moves more than the review says.** `Browser.Stop` and the headless cursor swallow `InvalidOperationException` from this very path. With only the throw changed, `browser.stop` on a dead pipe would fail and leave Chromium running. Both filters now take `AppException` too, by reading: no test stops a browser whose pipe is dead. `screen`'s `Tab` has the same filter, but the event queue it runs on swallows everything, so it is untouched. What a start answers on this path changes: the pipe's own error, no longer `BrowserStartFailed`.

**Nits.** Fixed: a signed Data at the depth limit reads back (`TheDeepestDataThatSigns_IsReadBack`); another Data's signature is refused (`ADatasSignature_IsNoOtherDatas`); the no-op in `Page`. Left: base64 written twice (two one-line uses, no type here owns bytes yet); a number's grammar twice (the text form also takes leading zeros); `Identity`'s two forms.

**Test gaps** filled, green at once: `AnError_KeepsItsCauses_ItsHelp_AndItsStatusInWords`, `AKindWithAKind_IsWrittenWhole`, `SomebodyElse_CanNotSignHere`.

**Smells checked** over the diff: none left that I see. New names: `StoreUnavailable`, `SignatureOfAnother` (error keys), `Detail` (what an error may say beside its message), `plangjs.list`. Locked core: no C# member added or changed.

## Gate

`./dev.sh full` on d247e357f (planghost): Modules 7232 / 1 failed, Types 1311 / 0, Wire 799 / 0 (4 of the skips wait on the signature branch), Data 978 / 0, Generator 207 / 0, Runtime 1679 / 0. plang tests: 567, 566 pass, 0 fail, 1 skipped.

- Red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too, with the same message.
- What is committed after d247e357f is `.bot/` only.
