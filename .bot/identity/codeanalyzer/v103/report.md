# v103 — identity-file a3a33c7c9 against 603f5dc2f (decision 205: a file's signature has no end unless its signer named one)

Verdict: **FAIL (coder), small**: the no-window refusal is unpinned. Everything else holds; with that one test (or the deletion) it is a PASS and tester is next.

## 1. Mutations (own worktree at a3a33c7c9, each reverted, tree clean)
- a file answers the message window (`file.Window` → `setting.Window`) → 7 of `SignedFileTests` + `ASnapshotInAFile_SignedPastAMessagesWindow_GoesOn` red.
- the base answers none (`path.Window` → no duration) → `TheSameBytes_FromAUrl_AreExpired` and `IgnoreNonce_KeepsTheAppsExpiry` red, nothing else.
- the location not passed on (`Wire { Location = origin }` dropped) → the same 7 + the snapshot-in-a-file test.
- the nonce's entry holds the reader's context → `ANonceWithNoEnd_LetsItsReaderGo` red, alone.
- no settings means already past (`Memory.Expiry`) → `AnOldFile_ReadTwice_IsAReplay…`, `ANonceWithNoEnd_…`, `TryAddAsync_WithNoSettings_IsHeld` and 4 of `ReadIgnoreNonceTests` red.
- **the no-window refusal removed (`_expires is null && Window.Error` in `Verify`): all of SignedFile, ArrivedSignature, SignedSnapshot, VerifyAction, SignatureExpiry green.**

## 2. Is there an order where a message with no window gets through?
Not by reading. A message has no window only when `signing.setting.expiry` is null, which a program can't do (`set %!signing.setting.expiry% = null` is refused: "Cannot convert null to duration"); a C# probe that sets it null shows the read refused with `LiveSignatureNeedsWindow` (the order: `Late` finds no end so not expired, then `Verify` refuses before the nonce). At `resume` the arrival's window was worked out once at the read (cached on the arrival), so a message that got through the read has it. `%x!signature.expired%` reports false for such a message, but none can be born. So the refusal is reachable only from C#, and nothing tests it: finding below. A location read off by a file (a named pipe or a mount that carries a message) has no end by the decision; replay is counted only while the process lives (the cache is memory): known in 205.

## 3. Held memory, many different .plang files read, each in its own child context, without `ignore nonce`
Probe (throwaway, reverted): 3000 distinct signed files decoded each in its own child context, contexts dropped, GC forced, bytes held by the app afterward: **1,372,576 and 1,446,816 bytes, 458-482 B per entry** (the key `nonce:<guid>`, the Data, the cache's own entry). Nothing more than that entry stays: with the reader's context held instead (the mutation above) it is **9,639 B per entry**, so the reader's frame, its variables and its call chain are not kept. The entry is never evicted while the app lives: 1 million files read is about 460 MB, the known backlog item.

## Bench (request part, A B A B, 603f5dc2f / a3a33c7c9, machine quiet, load 2-7)
sub request 246 / 246 / 244 / 246 KB, 1.06 / 1.07 / 1.08 / 1.17 ms; root request 4081 KB in all four, 24.75 / 24.22 / 23.55 / 25.86 ms (the two A runs differ by 1.2 ms alone, so inside noise); held memory 1.6 → 2.2 → 2.2 → 2.2 MB in all four. Level.

## Finding
Pin `Verify`'s unbounded refusal and `signing.setting.Window`'s error: one test that sets the setting's `Expiry` to null in C# and decodes a message (what my probe did: `LiveSignatureNeedsWindow`). Or delete both if the refusal can't be reached, since the setting's type is a non-null `duration`.

## Nits
- `file.Window` hands `context.Ok<duration>(null!)` for "no end": a null-forgiven duration in a Data; and `Arrival.Window`'s `Peek() is duration` reads it. A typed absence would say it without the `!`.
- `Wire.Location` and the json `Reader.Location` are `init` properties stamped at construction (`new Wire(...) { Location = origin }`): one more construction-time stamp; a constructor argument would hold it.
