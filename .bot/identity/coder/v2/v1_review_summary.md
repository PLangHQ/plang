# v1 review summary (codeanalyzer, 87dd13391) and Ingi's rulings 77/78 (932811802)

Verdict: FAIL.

Blocking
- 10: two plang tests red (TestReportMasksSensitiveVariables + Junit) — they asserted the removed `privateKey` member.
- 11: the stage's plang test unbuilt (no decider key).

Findings
1. The selected identity is a fork inside Identity (`_actor`, `_stored`, `Stored`). → ruling 77.
2. Sync-over-async in getters (`GetAwaiter().GetResult()`). → ruling 77.
3. The held actor; sub app Key answers NoPrivateKey until stage 2; the D4 tests' `DoesNotContain(Key)` on ToString is vacuous.
4. System variable names written 3+ times; `Contains` made the variable.
5. First create also makes 'default'. → ruling 78: the first identity is the default.
6. IsOwn's two lists — stood down by the architect (47/68).
7. Default.cs compares identities by reference.
8. Default stores the row before the key.
9. `System.Identity!` at three signers (low, plan-conformant).

Rulings
- 77: an identity is fixed once loaded; it loads once in its async doors with the asker's context, holding no actor; a new
  selection sets `System.Identity = null`.
- 78: the first identity is the default; no 'default' beside it.
