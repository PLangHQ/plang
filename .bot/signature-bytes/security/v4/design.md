# signature-bytes v4 — stage 2 reshaped (plan at 30a7afe0f, decisions 14–21), by reading

Verdict: PASS with one change (A) and one answer for the headers (B). Nothing probed, nothing built.

## A. The layer "the app's own when nobody else signed it" must not say the app vouches (change)
A value an api sent unsigned, saved, then read back, would hold an app signature in `Data.Signature`. Sent on to a friend, that reads "this app signed it", a claim the app never made: the save only kept it. Today such a value stays unsigned.
Fix, one of: the layer carries a reserved contract (as `plang snapshot` / `plang encryption` do) and a receiver treats it as no claim; or the send drops it (the chain a send writes holds only signatures somebody made with `sign`, or that came in). Say which in the plan, and add the row: unsigned api answer, saved, read, sent on: the friend sees no signature from us.
Related, same rule: rule 6 ("a signature over a record the app keeps never leaves the app") and "the value is always a layer" must agree on the layer itself: the outer record signature is dropped at send; the inner one is the question above.

## B. Looked at, no change
- A stranger's record that holds a layer: read in `Out`; `name`, `properties`, `inside`, `encryption` are skipped there, and only the record under the outermost signature may hold one. Their layer says no more than their signature does. OK.
- `inside` and `!` believed only under the app's own signature, read from the bytes just checked: OK, provided "own" is `setting.IsOwn` on the outermost signature after it verified, and `Arrival.Sent` is set by the transport, never from the bytes. Pin: our own saved file arriving as an http body / a channel message is read as a message (no `!`).
- An old file of ours put back, or one file put in place of another: the app's signature does not say the file's path, so file A's value and `!` read as file B. That is a rollback/swap by someone who can write the app's folder (same actor as the store; accepted before for the value, now it also carries believed `!`). Cheap to close: the record's name or path under the signature (the file keeps no name, so a path hash), or accept and say it. I'd accept and write it down.
- Reserved `!` names read back from a file (`signature`, `sender`, `encryption`, `verified`-like): refuse them in a normal file as the store does; a pin.
- A `!` path in `inside`: only member and index, no method or variable. OK. Cap the number of rows and the depth (a signed own file is trusted, but a corrupt one must not exhaust).

## C. Headers kept in a normal file (`Describe`, `http/code/Default.cs:537`)
Request headers are shown through `ShownHeaders` (only a header made from a secret is `****`). Response `Headers` and `ContentHeaders` are written as they came, `Set-Cookie` among them. A cookie is a bearer credential; a `.plang` file is the thing a person hands to someone.
My word: **not all kept, and not "mark as secret"**. A secret on a `!` stops the save and names it (15), so a cookie as a secret would stop every save of an answer that sets one. Write them as `****` instead, at `Describe`, as the request side already is: response `Set-Cookie`, `Set-Cookie2`, `WWW-Authenticate`, `Proxy-Authenticate`; request `Authorization`, `Proxy-Authorization`, `Cookie`, and any header whose name holds `token`, `secret`, `key`, `session`, `auth` (a name list is weak, but the failure is a visible `****`, not a leak). A header a step needs the value of is read from the live answer, not the file.
Better still if Ingi agrees: request headers are what the app sent, not about the answer; keep none of them in a file (the store may keep them). That removes the case where `DefaultHeaders` from a setting hold a plain bearer that was never marked a secret.

## Outcome (architect's reply, 2026-12-31)
- A: no change, a pin instead. Taken: a send already signs everything by us, and unsigned data keeps its sender's signature as its writer's (`data/schema/signature.cs:83`, `OneOnlySent_TheSendersIsAlsoTheWriters`), so the friend sees the same with the layer. Pin: unsigned answer saved with a `!`, read, sent on: `!signature`, `.list` and contract equal one never saved. Red means my change stands. Accepted.
- B: all taken (own file as a message is a message; `Arrival.Sent` from the transport; reserved names refused; bound on `inside`); a file in place of another is accepted and written down.
- C: `****` at `Describe` by standard names only: response `Set-Cookie`; request `Authorization`, `Proxy-Authorization`, `Cookie`. No name guessing. Residual: a custom credential header (`X-Api-Key`) set from a value not marked secret stays readable in a file; a step that takes it from a secret is `****` already. Live-answer cookie no longer readable by a step: Ingi's to say.
