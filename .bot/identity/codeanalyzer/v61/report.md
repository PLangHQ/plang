# codeanalyzer v61 — 503e7503b (merged f9d32b423): `sign` opens with `await Data!.Value()`

Verdict: **PASS**, one note on whose question it is. One-line change; no test touched. I did not re-run the sweep (the diff is one line in `sign.cs`; its pin `AValueSignedUnread_VerifiesAfterItIsRead` is unchanged). Bench not run.

## Probe: sign a failed Data (throwaway, reverted, tree clean)
A variable holding a failed Data (`Fail(Boom)`), signed through the action:
1. failed, plain text item → `success=False`, error `Boom`, holds a layer (the signed failure).
2. failed, item a path to a missing file → same.
3. failed, `Ctx.Error(Boom)` → same.
4. failed, item an unread json literal (a load) → same.
So the sign still answers the signed failure in all four; nothing threw, nothing changed for a failed Data's result.

## Does `Value()` load a failed Data?
Yes, by the code: `data/this.cs:373` `await _item.Value(this)` is unconditional; `Success` gates only the **rebind** (`:374`). So `await Data!.Value()` on a failed Data runs its item's load (a file's read, a parse) and an item that throws on read propagates **loud** (the doc: "No catch here"), where `if (Data!.Success)` skipped it. I could not make any of my four items throw (a path's `Value` is lazy, the json literal parsed): the throw branch is read from the code, not observed. Consequence: a failed Data whose item can't load would now throw out of `sign` instead of answering the signed failure.

## Whose question is it (tests 1/2/3/5)
**Value()'s.** Test 5 (opens a value it doesn't use): a failed Data's value is never used (its digest writes the error), so the *load* is wasted work and the throw is wrong; the action cannot know and shouldn't ask (test 2: the action asking `Success` was a Data question answered at the caller, which is why 503e7503b moved it). The fix belongs in `Data.Value()`: a failed Data answers its item as held and loads nothing (`if (!Success) return _item;`, one guard for every opener, beside the rebind's own `Success` check). This is the root; the action's line is right as written and needs no change. It touches `data` (locked core: a behavior fix inside, not an addition) — the architect's call whether it goes now or with K3's Value() work.
