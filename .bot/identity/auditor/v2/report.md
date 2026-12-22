# identity — auditor v2, at 1350a6f3a (code as 630f182d4)

**Verdict: PASS.** v1's four findings are closed, and 204 holds.

## v1's findings

1. **Closed** (202, d1349d372). `CheckOwnFolderTests` is my case with the shipped event bound: ok, nobody asked, nothing
   kept, with a control that asks outside the app. Ran, 13 of 13. A check on a link outside the app that leads in is
   still refused; it gives no access and is in the backlog.
2. **Closed** (9c3c2f1f2, 4676b666b). The `give permission` advice is gone and the folder case says why. Read;
   `HandlePermissionDeniedTests` ran, 40 of 40.
3. **Closed** (203, 5aacf9cd0). `resume` asks the end before anything is restored. Read; `SignedSnapshotTests` ran, 22 of 22.
4. **Closed** (c82209568). Read.

## 204

Holds against the snapshot decisions (150, 155, 157): the restored variable is a new Data over a value that never
changes. `ARestoredVariable_AnswersAsItsOwnActor_WhoeverRestores` (9bb0b010e) answers codeanalyzer v102's open nit.
`VariablesSnapshotTests` ran, green; not mutated.

## Worth knowing, not blocking (read)

- 203 asks the whole end, the arrival's window included (`signature/this.cs:60-73`, `:248-250`). A snapshot with no
  expiry of its own, read from a `.plang` file and resumed more than the signing setting's window (5 minutes) after it
  was signed, is now `Expired` at resume, though its read was in time: `read file 'run.plang'`, `ask user`, `resume`
  with a slow answer. Security v3 says so for a callback; 155 and 203 together mean it.
- `SignedSnapshotTests.cs:7` and `:167` still say a file kept at rest has no window and no replay. The test under `:167`
  proves the opposite.

## For docs, added to v1's list (read)

- `Documentation/v0.2/snapshots.md:63-69`: `SnapshotSignatureInvalid` is gone: a changed snapshot is refused by its read
  (`DataHashMismatch`, 167). `Expired` is missing (203), and so are once per arrival (`NonceReplay`) and the window (155).
- `snapshots.md:79`: the hash is checked by the read (`signature/this.cs:91-105`), not by a verify in `Ed25519.cs`.
- `snapshots.md:83`: an edit not signed again is `SnapshotUnsigned`.
- `snapshots.md:8-11` and `:55`: "resumed later" holds only within the window, unless the signature has its own expiry.
- `Documentation/v0.2/architecture.md:503` and `docs/modules/callback.md:33`: `SnapshotSignatureInvalid`.
- `os/system/modules/snapshot/resume.description.md:3`: the refusals don't name `Expired`. A teaching edit, so the
  fixtures are re-run.

## What I ran

`CheckOwnFolderTests`, `SignedSnapshotTests`, `HandlePermissionDeniedTests`, `VariablesSnapshotTests`: no red. Not run:
the gate (it ran on 630f182d4), `plang --test`, the bench, mutations. The tree is clean.
