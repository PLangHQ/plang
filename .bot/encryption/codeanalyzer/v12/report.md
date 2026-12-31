# v12: the v11 rulings (619ee7f26..23cc8140c). PASS

## Blocking
None.

## v11, closed
1. The app's own run, encrypted and kept again, goes on: saved to a file three times; two store rows then a file; row, `encrypt`, file, row; under a second default identity; with `signing.setting.hash` changed, with and without a `sign` first. The one refusal is `encrypt` then `decrypt` by steps in one run, which decision 61 already lists as the cost.
2. `SavedRun()` is a run the app took and has its control.
3. A run that goes on keeps what `over` answers, so "in place of its own" holds for a run again.

## Mutations (all reverted)
| line broken | red (encrypting, SignedSnapshotTests, signing) |
|---|---|
| writer: the mark back in the hashed record | 6 |
| `Decode`: a mark opens beside a value that isn't closed | 1 (`ARowOfATrustedSigner_WithAMarkPutOnIt_HoldsWhatTheySigned`) |
| `Under`: the first signature not kept | 4 |

Unbroken: encrypting 501, SignedSnapshotTests 44, signing 209, none red.

## Non-blocking, for the docs (by reading)
1. The mark is under no signature, so one who can write the app's store can take it off a row and the row still verifies; the value is then saved open by a later `save`. One put on only closes a value that was open, with the app's own setting. That follows from the ruling (as the name); one line in the docs would say it.

No full run and no bench, as asked: the writer's change is one reference compare.
