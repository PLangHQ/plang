# v106 — cleanup-errors at 739a95cb6 (ebabf6aa3 key, 3ad2bd69b channel, 16abf165d assert, e14a9167d on.error, fb82b11eb choice gone)

Verdict: **PASS with two findings the coder can take with it** (1 and 3 want a pin or a decision; none changes an answer today that I could show).

## The key, against the code (what `Data`, a file, a url, an image, a signature let a step read)
Walked `data/this*.cs`, `content/this.cs`, `url/this.cs`: `Value`, `Properties`/`Property` (the attachment), `Signature`, `Error`, `Path`/`Parent`, `Handled/Returned/ReturnDepth`, `Created/Updated`, history, file/url facts (`Fact` = public members: path, size, host, isLoaded, kind, mimetype).
- In the table and in the code: value, type/kind/template, none/null/unread, properties (bag and member), signer's key, history (what it came from), file bytes and path, url path, rendered text.
- **Missing from the table: `Created` and `Updated`** (`%x!created%`, `%x!updated%`, `data/this.cs:207,210`). A step that reads when a variable was written can answer differently for the same value. The reason to leave it out is the same as the signature's nonce (new on each set, so every re-set would miss) and the clock; say so in the table. Finding 2.
- Left-out reasons checked: `handled/returned/returnDepth`, `parent`, `context`, `isInitialized`, `signature.expired` (clock), nonce/created/hash: none carries a fact a step is taught. Agreed.
- File `exists`/dates: outside the value, a goal's own read; agreed.

## Mutations (CacheWrapTests, 83 green on the tip)
| Part | Result |
|---|---|
| named variable's held value (cacheable) | red `ItsKey_ReadsWhatANamedVariableHolds` ×11 |
| signer's key | red `ItsKey_ReadsWhoSigned`, `…WhichRowWasSigned` |
| property members (`data.Property`) | red `ItsKey_ReadsWhoSigned(added)` |
| history (`from`) | red `ItsKey_ReadsAFilesBytes`, `…WhereAFileIs` |
| `now` (rendered text) | red `ItsKey_ReadsTheVariablesOfAFileThatHoldsThem` |
| row separator byte | red `ItsKey_ReadsWhichRowWasSigned` |
| **`data.HasProperties` bag branch** | **nothing red** |
| **unread's `Status`** | **nothing red** |
| channel Signing refusal | red `Set_WithAKeyItCantUse_IsRefused…(Signing…)` |
| empty message filter (`IsTruthy`) | red `Handle_AFilterThatReadsToNoValue_MatchesNothing(Message, )` |
| choice-gone guard | red `ARowOfATypeTheAppDoesntHold…({"choice","gone"})` |

**Finding 1 (unpinned):** the `HasProperties` bag branch and the status in `unread` are not needed by any test. The first may be doubled by the store write (properties ride in the write), then it is dead; the second changes the key only for two failures differing in status alone. Either name the test or delete the lines. Deletion test, so it counts.
(Encryption refusal not mutated: same shape as Signing, one `if`, tested by the same row family.)

## Questions
- **The url has no pin of its own.** Its path is in the key (as the file's, `ItsKey_ReadsWhereAFileIs`). Its content: `Whole` reads `data.Copy(context).Value()`, and a url reference's value is its fetched content, sampled once per reference instance (`content/this.cs`: "sampled once", kept in `_bytes`). So a key over an UNLOADED url reference makes the request, on every lookup, a hit included, unless the same instance was read before. I could not show it: the test app answers a url read with no value and no request (0 hits on a local listener, read ok, value null). By reading, it follows. A pin needs a url test mode or a fake fetch; or the decision that a url's content is not in the key. Finding 3, the architect's to rule.
- **Read twice / asked twice:** a file reference already read costs no second read (`_bytes` kept; the pin `ItsKey_OfAFile_IsTheSameOnceItWasRead` holds it). A file given as a path (not read): key 17 KB, no read. A reference held as a read file: the key reads it once and the action then finds it loaded. The permission gate is passed once by the read, not by the key.
- **4 (`IsTruthy`)**: `Message` is `Data<text>`; text `IsTruthy` is `Length > 0` (`text/this.cs:454`). Empty only: `"0"` and `"false"` are text of length 1 and still filter. Pinned for `""`.

## Cost (bytes, stable; tip)
| | via variable | one digest | from `.pr` |
|---|---|---|---|
| 1,000 rows | 11 MB | 5 MB | 13 MB |
| 10,000 rows | 109 MB | 55 MB (1.98×) | 127 MB (2.3×) |
| file 5 MB, a read reference | key 80 ms, 63 MB (12.7× the file) | | |
| file 5 MB, held as a path | 0 ms, 17 KB | | |
**Finding 4:** up from 1.66× / 1.9× at v105: the walk now opens each row's properties, history and signature. Still bounded (no per-row digest, 8× under the v104 199 MB at 10,000 for a variable: 109 vs 199 MB), but a 5 MB file read costs 12.7× its size per lookup; the bytes are read, decoded, then written. A value with the bytes digested straight (`Plain`) would not copy. Not blocking; the key's cost on a big file is the next place to look.

## The gate
- `ModulePageTests`: 1 red of 8, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`. The same red on the parent e720f3533: pre-existing, not this branch.
- Full C# sweep on the tip: Modules 1 red (that test) of 1919; Types 1096, Wire 692, Data 938, Generator 195, Runtime 1479 all green. SurfaceTests green.
- `plang --test` (rebuilt first): 334 total, 333 pass, 0 fail, 1 skipped.
- Bench birth/request not re-run: the diff adds a guard to the type reader (a `ClrType` check per read of a row) and a refusal in `channel.set`; nothing at birth or per request. Cost of the key above.

## Other
- Finding 5 (nit): `channel/type/goal/this.cs` `if (signing is { } s) Signing = s;    }` — the closing brace sits on the statement's line.
- The constructor's `encryption`/`signing` parameters are unused now and stay (locked surface); fine as the coder says.

Mutations announced and reverted; plang-review clean.
