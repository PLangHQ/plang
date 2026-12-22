# codeanalyzer v45 — 63d6a2e3d (v43 1+2) and 87656264e (v44 1–3)

Verdict: **NEEDS WORK** (one pin: `Delete` alone is not pinned as held). Sweep: Modules baseline red only; `plang --test` 325/324/0/0/1 skipped. PermissionTests 20 total, 0 failed, 10 skipped here (no Landlock).

## Security
- **Expiry is verify's one answer.** `Signature.Expired` has one caller: `Ed25519.Verify` (`Ed25519.cs:95`), the first clause, before contracts and the signature itself. `Default.Check` reaches a row only through `signing.verify` (`Default.cs:49`, one call per row), and `ISigning` has one provider, so every path a row takes to the check passes it. The `Verify` is `virtual`: a future provider that overrides it must carry the clause, which no test pins at the provider (the permission pin passes through Ed25519). Note only.
- **`Held` from `Peek()`** (a birth fact: `Named` = peeked item present and not `@null`). Mutations (announced, reverted, `git status` clean):
  - `Held = false`: **7 tests fail** — a fenced step running free is caught.
  - drop `|| Named(asked.Delete)`: **0 fail**. A step that names only `Delete=[…]` would run free, and no pin names it: the kernel-guarded `Write_NeverDeletes_DeleteDoes` is skipped here, and every runnable pin fences with Read or Write. **Finding 1:** add a pin (no kernel needed) that `Delete`-only is held (refused `PermissionNotEnforced` where the kernel can't hold; a `Delete=%none%` ref refused).
  - A free step held: a list left out arrives as its null fallback → `Named` false → free (the earlier free pin runs). I could not make one held by a null; a `%ref%` holding none is named (pinned: `NamedFoldersHoldingNone`).
- **Bad-folder refusal is back after `Locate`** (`program/this.cs:47-51`: `Locate(sandbox: fence.Held)` then `Hold`, whose first lines are the three `Take`s), as before c94800c36; `Take`s run before `Unavailable()` so `PermissionInvalid` still beats `PermissionNotEnforced`, and the gate (`Authorize`) after. No refusal lost.
- **Pins:** `AFolderTheAppMayNotGrant` is `Kernel()`-guarded and asserts `PermissionDenied` (reads right); `AnEmptyList_WhereTheKernelCantHold_IsRefused_NeverRunFree` runs here and asserts `PermissionNotEnforced` plus no file written: it killed the `Held=false` mutation. 10 pins skipped on this machine, so the gate's per-verb refusal is still asserted on no machine seen. Carry: one Landlock run before 130 closes.

## Lifecycle (v44 ask) — landed
`new Sandbox(asked)` born from the step (`IProgram`), `Held` a get-only birth fact, `Take` private, `Hold(program)` the only door; the caller's three `Take`s and the verb↔list table are gone. The reflection is: the `_context => _asked.Context` expression-bodied private property is a creative-ish alias (`_context`) of `_asked.Context`; fine. v43 2: `Properties.Read` back to plain `ctx`; the `Expired` clause deleted; both matched the findings.

## Standing
No surface change. Mind the order dependency in `Hold`: `Take`s fill `_rules` as a side effect of validating, so `Hold` called twice would double-take (idempotent through the dictionary; harmless).
