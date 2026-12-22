# v100 — identity-folder a4c0d3ef1 (decisions 199, 201, the Cover fix, the pins)

Verdict: **PASS.** Every mutation turned red its own pins. Nothing wrong lets through `source.Holds` by reading.

## Mutations (a worktree detached at a4c0d3ef1; each reverted; tree clean)
One at a time, single classes:
- `IsLegible`'s `"` removed → `AnAppInAFolderThatIsntLegible_AsksNobody(x" asks…)` and `ANameThatIsntLegible…(x" for this run…)` only. The control and bidi rows stay green, so the quote has its own two pins.
- the folder check in `PermissionDenied.Request` removed → the 3 `AnAppInAFolderThatIsntLegible_AsksNobody` rows.
- `Full` = `this` (the asker's own `/`) → `TheQuestion_NamesTheAppByItsWholeFolder_NeverByItsKeyOrTheNameItChose` red, with the `ANameThatIsntLegible` rows (the question names the wrong place).
- the identity handed whole, not the public key alone → `ARequest_HandsTheHolderTheAskersPublicKeyAlone` only.
- `source.Holds` without the no-backslash half → the doubled-escape row of `AQuotedTextHoldingAQuote_IsHeldByItsCharacters`. `Holds` answering false for variables → the quote-and-variable row. One test, each half its own row.

## The wrong answer the new `Holds` condition could let through
By reading, none new. It answers by the source's characters only when the quoted text has no backslash; the characters differ from the written form only in what the writer escapes (`"` → `\"`, `\n`), and a backslash in the quoted text sends it back to the written form. An answer that drops the quotes round a variable, or doubles a backslash, stays refused (both pinned).

## Notes
- The built `.pr` gained an `Unsure` warning on step 6 (`variable.set`, 0.89). It is the builder's output, not a defect.
- Decision 200's pins (4311967d5) read and mutated earlier (v99); `ASignaturesTimes_AreTheMachines_WhateverNowUtcIsSetTo` and the identity-created test are in.

## Speed
- Data and Wire suites alone on a4c0d3ef1: Data 27 / 27 / 28 s, Wire 24 / 27 / 25 s (before: 28 and 25). On 3640856aa: Data 17 / 27 s, Wire 24 / 25 s. **Level**: the 45 s in the gate was load (the shared compiler servers were busy).
- Bench request part, 3640856aa → a4c0d3ef1: sub request 243 → 246 KB (band ±10), 1.26 → 1.08 ms; root request 4081 → 4081 KB, 24.5 → 23.6 ms; held memory flat (2.2 MB). Signing is a hair cheaper, as expected.
