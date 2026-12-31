# v11: decision 61 (e26a81587..619ee7f26). FAIL

The rule holds against the ways round v10. It breaks the app's own run, and the tests for runs are built on a run that can never go on.

## Blocking

### 1. The app's own saved run no longer goes on once it has been encrypted and is kept again
Pattern 1 (saved data maps by a view and its tags). Regression against e26a81587.

A run the app took (`app.Snapshot`), then `encrypt` + save (or `save ... using encryption`), then read in the next run:

| then | e26a81587 | 619ee7f26 |
|---|---|---|
| resume as loaded | goes on | goes on |
| save again to a file | goes on | the file never opens: `CreateItemDeclined`, the value stays closed |
| kept in a store row | goes on | `DataHashMismatch` |

Both ways of encrypting, and each later open. An `encrypt` then `decrypt` of an opened run also answers `DecryptFailed` (seen on one Eve sent).

Cause: a run that goes on keeps its earlier signatures (`snapshot.Under`), and the new one takes its digest from the one under (`identity.cs:157`, `under?.Top.Digest(kind)`). The first was made with no `!encryption` mark on the Data. After the load the Data has one, and the plang writer writes it in the Snapshot and Store views (`wire/kind/plang/writer.cs:130`), so the bytes are no longer what the digest covers. Confirmed: with the mark left unwritten, both paths go on (that is diagnostic only, it drops decision 18).

So what a signature of a run covers must not depend on the mark (direction, not tried). The test belongs beside `ASavedRunReadFromItsFile_AndSavedToAnother_GoesOn`: the same, through encryption, to a file and to a row.

### 2. `SavedRun()` is a run nobody can resume, so its tests can't fail for the reason they name
`EncryptionTests.List.cs:576-581` reads the run back from its text. That one is `Arrived`, so the app's signature gives it no word, and it is refused with or without anybody else (seen: a run made so, saved and loaded by the app alone, answers `SnapshotNotTheApps`). Nine awaits of `SavedRun` / `RunClosedByEve` in `.List`, `.ClosedAgain` and `.Vouch` expect a refusal.

`await Ctx.Variable.Set("run", await _app.Snapshot(Ctx));` in its place: all stay green but one.

`ASavedRunSignedAgainWithAContract_DoesNotGoOn` goes red: **the app's own run goes on after `sign %run%, contract: ["I have seen it"]`**. The contract sits over the first signature, which still says the word. `OneTheAppSignedWithAContract_IsNotGoneOnWith` passes because it signs through `Identity.Sign` with no `over`, which no step does. By decision 61's words ("the first signature says it") it goes on; the test says it doesn't. The architect says which; then the helper and that test follow.

## Held, by a run (with a run the app took)
Eve closes the app's run for the app, and then: saved; kept in a row; `sign`; a `!property` then `sign`; a second default identity; in a list then `decrypt`; in a form then `decrypt` (file and row); taken out of the form. None goes on. A closed value: `encrypt`ed again by the app and saved twice, or in a row under a second identity: the inner one stays closed.

The identities list that can't be read: by reading and the coder's test, the sign fails.

## Mutations (all reverted)
| line broken | red (encrypting, SignedSnapshotTests, signing) |
|---|---|
| `Opens`: own sender opens with no word asked | 34 |
| `Opens`: any key's word, not the closer's | 1 |
| `Refusal`: the signers not asked | 1 |
| `Refusal`: the sender not asked | 3 |
| `Refusal`: the word not asked | 15 |
| `Refusal`: the unsent arrived one not asked | 1 |

## By pattern, what the architect doubted
3. `Identity.Signed` and the three `asserted` functions. No owner there would ask once without a member on `item`, and the callers differ in what they may say (send: the closed value's word; sign and take: the run's), so the function is the caller's say, not a second answer (pattern 12). One piece can go, non-blocking: `app.Snapshot`'s `value is snapshot.@this { Asserted: ... }` is always true there; `_ => [snapshot.@this.Contract]` says it, as the test extension does.
4. `app.Snapshot` (`this.Snapshot.cs:25-36`) repeats the body of `wire.Of` to give the bytes the type `dict`. That is a second birth of a wire (pattern: one concept, one birth method). `wire.Of` taking the type would keep one. Non-blocking.
5. By reading, non-blocking: on a run that goes on, `sign` and a send keep the app's own earlier signature, so `sign.cs:20-21` and `Identity.Send`'s summary ("in place of its own") are wrong for a run, and repeated `sign`s of one run stack up to 256.

v10's two small ones (`Refusal(count)`, `IsRow`/`Reuse`): done.

## Bench (request only; birth isn't touched)
A B A B, parent e26a81587 against 619ee7f26, `DOTNET_TieredPGO=0`: root request 3204 / 3195 KB against 3206 / 3198; sub request 172 / 174 against 172 / 172. Inside the band. Held 2.0 MB, no growth, 0 failed.

No full run, as asked.
