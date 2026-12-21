# codeanalyzer v86 — 97d54c745, c4f3ef5de (173), 1f1d745de (174, merge 9c7c5280c)

| HASH | verdict |
|---|---|
| 97d54c745 `check.Signer` removed | PASS |
| c4f3ef5de 173, `permission.request` takes the error | PASS (the `is PermissionDenied` fork is the backlog's) |
| 1f1d745de 174, a plang file proves itself at its read | PASS with nits |

Sweep at 9c7c5280c: Modules 1609 with 1 red (`ATeachingFileThatCantBeRead…`, known), every other suite green.

## 97d54c745
`Signer` slot had no reader (compile proves it). Two pins for the gate's refusal read in a recovery; pass. PASS.

## c4f3ef5de (173)
Mutations (reverted, clean): refusal branch always `Context.Error(error)` → `ARequest_WithNoHandler_IsTheMiss_AsItIs`,
`ARequest_IsAnsweredByThePlacesApp_…` and `TheGatesRefusal_HandedToRequest_AsksTheHolder` red. `PermissionDenied.Request` asking with no
path/verb → `ARequest_ForAConsentSaidNoTo_AnswersTheRefusal_AsksNobody` red. Golden `Path, Verb → Error` only.
Fork: `error is PermissionDenied` in `Start` (type-switch on the slot). The commit states why (no type for an error's subclass, backlog
option (a)); tracked, not new.

## 1f1d745de (174)
Walk: every file read goes `path.file.Read` (`this.Operations.cs:59-65`): it makes the reference through `Kinded(...).Create`, then
`content.Type.kind.Check`. The only other maker of content is the url (`http/this.cs:171`), checked at first use (below). `as <type>`,
template reads and shortcut reads all land through that one `Read`. No other site makes a `file` reference (grep).
- Nonce once: the `Check` decodes once and keeps the success; `Value` starts from the kept decode (pin `…OpensTheOneDecode`
  asserts the same Data). A failed decode is not kept; a refused one (replay, hash) stays refused: the nonce is counted only at the end
  of `Verify`, after every other check, so a refusal never took one.
- http: `Decode` checks where the answer arrives (167); the two opens are gone; `ASignedResponse_NeverUsed_StaysUnparsed` pins it.
Mutations (reverted, clean): plang's `Check` override returns null → `ATamperedPlangFile_FailsAtTheRead` and
`TheSameSignedFile_ReadTwice_IsReplayAtTheSecondRead` red. `await decoded.Value()` inside `Decoded` →
`…ReadsWithItsValueUnparsed_AndItsFirstUseOpensTheOneDecode` red. `await read.Value()` back at `Default.cs:485` →
`ASignedResponse_NeverUsed_StaysUnparsed` red.
Nits:
1. `content.Release()` has no caller anywhere (PLang, PLang.Tests) and now also clears `_decoded`: if anything ever called it, the next
   `Decoded` would decode again and refuse its own nonce (NonceReplay). A production member nothing calls: remove it (boy scout).
2. A url's content is checked at its first use, not at the read (`Value` → `Decoded` → `Decode`). It is never bound with a Signature
   unchecked (a Data takes one only by `Carry` after a decode), so nothing trusts it unchecked; the file/url asymmetry is the
   decision's ("no url read change").
3. `Decoded` is not single-flight: two simultaneous first askers of a url's content each decode and the second gets NonceReplay. A
   file cannot reach it (its read already decoded); for a url, a parallel use of one reference could.
