# v15: encryption, decision 65 (dd79384b3, read at 7e480f127): PASS

By reading, one mutation, no bench (as asked).

## The plain number (v14's find)
Fixed: what a step wrote and nobody has signed is opened before the app signs it (`identity.cs:156`). `EveryTypeSentTests` sends `5`, `1.5`, `12.34` and a number past `long`, saves them open and with the app's own key, read first or not, and reads them in the next run. For a friend or a password it goes the same way (by reading: `encrypt` passes a view plang doesn't keep, so the condition applies).

## By what calls it
- **Send, save, `encrypt`:** only a `source` that is built (a step's literal) is opened. Content read from a file or a request isn't built, so it goes as it came. Opening changes the declared type's kind, which is what was wrong; nested rows were already written with theirs.
- **A store row, a permission, a setting, a snapshot:** their views keep, so nothing changes. A snapshot is no `source`.
- **A secret:** no new way out. The signing that follows stops at it as before (`InsideException`).
- **A failed result:** left as it is (`settled.Error == null`). A literal that can't be read now stops at the sender with the read's error, as decision 65 says.
- **Somebody else's signature:** `settled.Signature != null`, not opened.

## Tests
`EveryTypeSentTests` and `EncryptionTests.TakenOut.cs` hold what they say. `SignInTurns` does what the `sign` step does (open, then `Sign` with `Without`), less the contract and the run's word, neither of which those tests use.

## Mutation (reverted)
The condition switched off: `EveryTypeSentTests` 12 red of 126, all numbers. Back on: 126 green.

## Still so, known
A sender other than plang that writes no kind (decision 65, with 62). Json over http, never read and sent on (with 62).

## Minutes
Mutated run 1.1, clean run 0.7, both with their build. Whole review about 5.
