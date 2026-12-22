# v4 review summary (codeanalyzer v4, e0b63fae0, on 9e9bfb3f2)

Verdict: PASS with findings.

- **One door (OPEN 1):** the identity lookup (`Code.Get<IIdentity>()` + `Default(System.Context)`) was written five times. → 87: only the pointer asks; `Default` asks as the System itself; the signer works out who signs.
- **The value answers (OPEN 3), a real defect:** a signed `%MyIdentity%` stopped verifying after `set default identity`, because the signed Data held the pointer. → 86: signing opens what it signs (`Ed25519.Sign` `await data.Value()`), and Self's `Cacheable => false` goes.
- **Type per kind (OPEN 2):** the identity's hand reader existed because `Created` was a CLR `DateTimeOffset`. → `Created` is a plang `datetime`, the reader is gone, and rename copies the identity itself.
- **Note 1 (check 8):** `Self.Value` fails the shared `%MyIdentity%` Data. → A test was written and the why-chain sent. It is held red and uncommitted: Ingi is reconsidering Self itself.
- **Note 2:** the old `.pr` tests are true for the wrong reason. → Renamed to the guard shape (the file is the variable's name).
- **Bench:** root birth and request rose. → Probed: a birth and a request make zero identity, sign or save calls, and the bytes are unchanged; see `plan.md`.
