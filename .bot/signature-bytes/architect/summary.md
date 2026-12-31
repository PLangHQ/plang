# signature-bytes: the architect's log

## 2026-12-31: planned

The plan is [plan/start.md](plan/start.md). Written by `ph-architect-webserver` at runtime2 d5846d1e7 by reading; nothing is run and nothing is built. `architect` runs the build, on Ingi's yes. It waits for Ingi's yes to the two rows under "The locked core" (3), and for security's reading.

| Stage | What | Status |
|---|---|---|
| 0 | security reads the design | pending |
| 1 | what comes from outside says only what is sent | pending |
| 2 | the bytes | pending |
| 3 | what plang keeps | pending, needs 3 |
| 4 | the signer's words, and P-384 | pending |

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A signature covers the bytes as sent, for C# and the browser alike. A signed Data keeps its bytes; changing the value drops the signature | Ingi, 2026-12-30 (`plang-js` 15, `encryption` 62) |
| 2 | The bytes live on the signature next to the data, so what drops the signature drops them | mine |
| 3 | What plang keeps for itself is the app's own record, whole, with the layer others signed in a `signature` field. The value is there twice: as the app holds it, and as they signed it | **asked of Ingi** |
| 4 | What a record from outside says that plang never sends is skipped, not refused, as `properties` is (`encryption` 60). A field said twice is refused | mine, security reads it |
| 5 | The key signs the signer's words, each after its length, as their characters were sent; no json | mine |
| 6 | A signature made for a row of the store never leaves it: what is sent of that row is signed anew. Today it goes along when both forms are the same | mine |
| 7 | Nothing reads an old signature: stores and `.plang` files made between the two merges start fresh, as `encryption` asked | mine, by the standing rule that nothing is kept for old versions. Ingi is told |
| 8 | plang learns to check P-384, by the name in the signature; it signs with Ed25519 itself | Ingi (`plang-js` 17); that it is on this branch is mine |

## Weighed and left

- **Only the signed bytes in the store, with the name and the notes on the layer around them.** One copy in place of two. But a note set on a row inside a signed value (`%order.lines[0]!note%`) keeps the signature and has no place in those bytes: it would be lost at the save, and nothing would say so.
- **Refusing what plang never sends**, in place of skipping it. Stricter, but the check would have to open every value to find it, and a newer plang.js with one more field would be refused by every older plang.

## Replaced decisions

| What | By | What changed |
|---|---|---|
| what I told `architect` first: the Data keeps the bytes | 2 | the signature keeps them |
| my first shape: the name on the signature's layer | 3 | the name is in the app's own record, under its signature |
