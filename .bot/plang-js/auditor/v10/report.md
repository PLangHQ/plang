# auditor v10: plang.js stage 2a after the auditor — PASS, next: docs

Judged `9205c6cb8` (code `b4d32e67c`), against `origin/runtime2` (`c37cb067b`, the branch holds its tip). Scope: the round since v8 in `js/plang` and its tests, the wire the merge brought, and the branch's C# differences from runtime2.

## Previous reviews
- **codeanalyzer v9 (PASS): agree.** "Is this this site's?" has one answer; nothing reads a node's members past the element.
- **security v3 (PASS): agree.** The `data:`/`blob:`/other-origin refusal is before the signature, on the only `fetch`. The signed bytes' escaping matches C#'s writer (probed below, not only read). Its `document` note stands.
- **tester v10 (PASS): agree.** Its hole (four prototype verbs unpinned) is real and small.

## v8's findings
A1, A2: fixed (`screen/element/this.ts`, node protected; every node member an input can hide is read off the prototype). A3: fixed (`channel/type/message/this.ts`). A4: two tests. A5: fixed (`type/item/call/goal/this.ts`).

## Findings

### B1 — minor, contract, deferred (stage 2b) — a signed answer the page sends on loses the signatures it had
`js/plang/app/type/item/signature/this.ts:46-57`, `data/this.ts` `copy()`, `channel/type/message/this.ts` `#signed`.
The merge taught the page to **read** a signature over another. Signing is unchanged: the record only is written and hashed. So `const answer = await a.call(); await b.call(answer)`, or `identity.sign(answer)`, sends the page's signature alone, where plang puts the sender's **over** the author's (`identity.cs`, `under?.Top`), so the receiver knows who wrote it and who sent it.
Probed: a value plang had signed twice, read by the page and signed, was accepted by plang with one layer.
It fails toward less attribution, never a false one. No server reads it until 2b.
Missed by: codeanalyzer, tester, security.
Suggestion: decide in 2b. Either the page signs over (C#'s digest of the signature under it, `Signature.Digest`), or it drops them on purpose and says so.

### B2 — minor, review-gap, deferred — only a plain text is pinned as accepted by plang
`PLang.Tests/Wire/js/plang/SigningTests.cs:101`. A form sends a dict, and the hash holds only if C# writes it back byte for byte. I probed 16 (null, empty dict and list, nested, decimals, `-0`, `1e21`, `1e-7`, past 2^53, past a long, non-ASCII and control characters, odd names, a request contract): **all accepted**. Nothing keeps it so.
Suggestion: a few dict rows on `Plang_AcceptsTheBrowsersSignature`.
Missed by: tester.

### B3 — nit, review-gap, deferred — tester v10's hole
`before`, `prepend`, `replaceChildren`, `closest` off the prototype have no input-name test. Correct by reading.

## Checked, no finding
- Wire of the merge: `contract` in the layer and the signed bytes, two values refused, a number keeps its kind, no name, `properties` skipped. No record writes a nested signature in either language.
- C# differences from runtime2 (browser catches, `long`/`decimal` from text): the same as before this round; no locked-surface addition; no `.pr` or `os/` file differs.

## Run
- plang.js tests, planghost: 160, 158 passed, 2 skipped (P-384), 0 failed.
- Full gate not rerun: the coder's on `b4d32e67c` (one red, `ATeachingFileThatCantBeRead_…`, known, root container); only records changed since.
- Probes were a temporary test file, removed. No source changed.
