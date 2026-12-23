# v107 — cleanup-errors 739a95cb6..86888a7e7

Verdict: **PASS**, one small unpinned detail (`.Distinct()`).

## Production
- **Brace** (`channel/type/goal/this.cs`): fixed.
- **`unread` status code** (`Status.Code.ToString()`): mutation (back to no status) red `ItsKey_ReadsWhyAValueFailed(Gone, why, 404)`. My v106 finding 1 was a real bug, as ruled.
- **Signature contracts**, the two claims the choice stands on, checked in the code:
  1. *`verify` compares them as a set, case aside*: `signature/this.cs:146-155` `Asserts` builds a `HashSet<string>(OrdinalIgnoreCase)` from the asked and `SetEquals(ContractStrings())`. True. The key's `ToUpperInvariant` + `Distinct` + ordinal `Order` is that equivalence.
  2. *No step can read them by name*: probed on the tip with a signed Data holding `["user","Admin"]`: `%x!signature.identity%` reads (control), `%x!signature.contracts%`, `%x!signature.contracts[0]%` and `%x!signature.nonce%` all read null (only members tagged for the reader, `[LlmBuilder]` on `Identity`, are readable). True today. The pin is the `verify`'s asking, not a read; if a step ever can read `contracts`, order and case would matter and the key would need them as written.
- Mutations (CacheWrapTests): contracts dropped, red `ItsKey_ReadsWhatASignatureAsserts` (×4); no ToUpper/Order normalising, red (same test, 3+); `.Distinct()` removed: **no behaviour test red** (only `ItsKey_TakesOneDigestOfWhatAVariableHolds`, the byte pin, moved, which is incidental). Finding: `("a","A")` must key as `("a")`, as `SetEquals` says; add it to `Asserting(...)` row. Small, the coder's.

## Tests (not mutated, read)
Pins for a file in a property, a failure's status, the url; `Ctx.Action` now throws on a dropped action (`Testing.cs`), the false-green shape closed. Not re-run by me: the tester runs the gate on this hash, as asked.

Mutations announced and reverted; plang-review clean.
