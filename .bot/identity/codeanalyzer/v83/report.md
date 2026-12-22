# codeanalyzer v83 — security: 9ef63e606 (decision 167, a signature is checked where it is read)

Verdict: **PASS** (two notes). Sweep at 9ef63e606: all suites green except the known `ATeachingFileThatCantBeRead…`.

## 1. Every way a Data gets a Signature
- `@schema:signature` has one reader (`data/schema/signature.cs`); it is reached only from `data.Wire.ReadBuffered`, and
  `ReadBuffered` has one caller: plang's `Decode` (`wire/kind/plang/this.cs:83`), which checks right after (line 87).
  The other `data.reader` callers (`json.cs:107`, `property/list:124`, `Entry.cs:107`, `reflection:280`, the action reader)
  read a row; none dispatches an `@schema` layer, so a signed envelope inside a json/jsonl read or a nested value stays plain data.
- The layer's nested `value` is read by `data.reader`, not by the schema dispatch: a signature layer planted inside a signed value
  is refused with the outer (`ANestedLayer_PlantedInASignedValue_IsRefusedWithTheOuter` red when Decode's check is dropped).
- Set by C#: `identity.Sign` (a local signing with the app's own secret), `Carry` (takes a read's signature after a content open
  whose Decode checked), `data.Copy` (same value, same signature). A change drops it: `SetValue`, `data.Set`'s keeps branch, `Hop.Write`
  (v81; pins red under the mutation). No path found that sets one without Decode's check.
## 2. View per door
`Decode(raw, context, name…)` takes the kind's own `View` (Out unless the format is Store-flagged): channel, http body, NDJSON line, process, archive, a plang
file's content (content/this.cs:94) all arrive in Out, so each presents its nonce; the sqlite store passes `View.Store` (this.cs:154) and
presents none. No door found reading plang in a view its table does not name.
Note (169/170's, not this commit): a plang *file* read is Out, so reading the same signed file twice presents its nonce twice
(NonceReplay). 169's `Nonce: count | ignore` is the answer; check at that review that a repeated read of one file works by default.
## 3. Mutations (reverted; tree clean)
- Drop the check in `Decode` (line 87): 9 of 38 ArrivedSignatureTests red (tampered wire, replay ×4, nested layer, store tamper,
  callback replay) and `OwnRowSignatureTests.AnOwnRowChangedAfterSigning_IsRefusedOnRead` red.
- Drop the nonce count (`arrival.View != Out || true`): 6 red (TheNonce_IsRememberedForTheWindow, DecodedTwice ×2, DecodedAtOnce,
  the two nonce-step pins, the callback replay).
- Drop `Counts`' `Expired` in `permission/code/Default.cs`: `AHeldPermission_WhoseSignatureEndsMidRun_StopsCounting` red (1 of 30).
## 4. The settings reader's own row (`actor/setting/this.cs:357`)
`Own(address) && setting.Success && setting.Signature == null` says SettingUnsigned only of a row that read; a row that failed its
read is refused SettingSignatureInvalid with the read's own error as cause (the mutation above turns that pin red).
## Patterns
- 11: none. 12: `Expired` (public) and `Late` (private: the refusal made from it) are one question with its refusal, not two answers.
- The removed members (`Check` in Settle/Value, `Arrival.Answer`, the signature's refusing `Get`/`Value`, the encode checks) leave no dead caller; golden holds those two only.
