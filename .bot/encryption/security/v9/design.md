# Encryption 2a, the layer's fields and the bound bytes (security v9)

Read: `.bot/encryption/coder/trace-4-the-layer.md`, decisions 29 and 30, and in the code `data/this.cs` (`_signature`, `Changed`), `signature/this.cs` (`Window`, `Refused`), `signature/serializer/Reader.cs`, `path/file/this.cs:70`, `channel/type/stream/this.cs:72`. Nothing run. Pattern: **saved data maps by a view and its tags**; **a value that arrives is named by its receiver**.

Verdict: **pass**. The fields `v, type, part, key, salt, nonce, value` can be fixed as they are.

## The fields

- Nothing in them says more than it should. `v`, `type` and `part` say the form, the algorithm and that it is the app's own part; `key` is the random id (E2: it says nothing of the key; it does let a holder of many files group the ones closed by one key, which the app needs it for); `salt` and `nonce` are random; `value`'s length says the length of the plaintext plus the tag (no padding; accepted). The outer signature, not the layer, says who signed and when it was saved.
- The bound bytes hold every field that decides what opens, each after its length, and the version first; the subkey takes the salt, type and part. Good. `salt` fresh per value is what makes AES-GCM's 12-byte random nonce safe (E6).
- Check value for the own part: **it can wait.** A check value matters where somebody who *knows* keys makes bytes that open under two of them (a password, a friend's pairs). Nobody but the app holds an own part, so no one can make a layer that opens under it and under another key; they can only replay a genuine one (rule 28's matter). Each part has its own exact set, so stages 3 and 4 add theirs. Say so in the plan, so nobody adds one to the own part later "for symmetry".
- Two small conditions: (1) the cap on `value` is checked **before** the base64 text is decoded and before any KDF (the order in the trace has it as item 5 after the signature check; keep it before the decode); (2) a layer that is refused as malformed is one error for every reason (no "unknown field x" naming what the reader looked at), the same as a signature's.

## Point 4: a path from outside that says "no end"

None found. `Window` answers no end in two cases only: the signature was read in a view that is not `Out` (the store's, or a run at rest), and a location that is a `file` (`file/this.cs:70`). The wire cannot set either: the location is given by the reader's caller, the view by the door, and `Wire.cs:101` takes `Location` from the one reading, never from the bytes. Anything that is not a file is a message window. What an outsider can do is put their bytes into a file the app then reads (`http.download`, unpack, `save` of bytes, `copy`: the raw doors of v7); the own part then still needs the app's own signature and the app's key, so only a genuine old layer of the app's comes back (the long shot Ingi ruled), and one signed by a signer in `%!crypto.setting.trust%` has no end from a file by design: a trusted signer's replay of a genuine layer is good for ever. State that in the trust setting's words.
Unpacked from an archive: no origin, read as a message, stays closed. Agree.

## Point 5: where else a signature comes off and the value stays

All the places a Data loses or never takes its signature (`grep` of `Signature = null`, `_signature`, `Changed`):
1. `Changed()` (`data/this.Navigation.cs:76`), run by `SetValue` (`this.cs:404`): a member set on a Data. **The mark must go here too**, for the arrived value; this is what the plan says.
2. `stream/this.cs:72`: the one the trace names.
3. `signature/this.cs:141` `Refused`: a copy with no signature put in an error as the evidence. If the mark stayed, the evidence is a bare layer with no signature in an error that may be shown, logged or sent. Closed bytes, so no disclosure, but it is the same rule: the setter drops it, and the test of rule 29 goes through this one too.
4. `signature/serializer/Reader.cs:29`: a signature read as a value. No layer in it. Not a place.
5. `Result.cs:47` (`_signature ??=`) and the constructor at `this.cs:94` take a signature from another; they must take the mark with it, from the same Data, never one without the other: a Data that holds a signature of one value and the mark of another is the failure. One test: for every member that makes a Data from another, signature and mark are both there or both not.
6. Anything that builds a new Data from `data.Value` alone (a channel writing a value, `Settle`, a conversion `As<T>`) has neither signature nor mark: that is a value with neither, written open if it was opened. Right (a closed value that is handed on whole keeps its mark by rule 29).

## The rest, a line each

- Point 2 (`!encryption` in the four places): yes. C4 holds only if each of them answers from the member: `content/this.cs:24` decodes the file to answer, which opens an own part at the read (rule 21), so the answer is "yes, it was encrypted" with the value open; fine, as long as it is not asked again on the opened value as if it were closed.
- Point 6 (`decrypt` reads the inner bytes with `Wire` and `signature.Check` itself): right, and the inner check must be rule 28's (the app's own, or the trust list), never "any valid signature".
- "Closed value is the answer, with no error": right for a read (no oracle); `decrypt` itself says why (`DecryptFailed`).
- `decrypt` of a value that was never encrypted: refuse with its own error, agreed; the error must not echo the value.
- Decision 30 (keep the inner signature by signing again over the other form): for Ingi. Security-wise it is safe if the signature that is made again is the app's own over what was opened, and the one inside is checked first; and **never** made when the inner check failed.
- Point 7 and the rename to `trust`: fine.
