# cleanup-errors security v2 — 739a95cb6 (production), branch at 640432aeb

**PASS.** v1's findings 1-4 are fixed; 5 has its docs line. One Low left in the key and two notes.

## Re-probe (temporary tests, not committed)
| v1 | Result |
|---|---|
| 1 by-name variable | `join %users%` cached: `alice`, then `bob` after the list changed |
| 2 signer | A step `call Report request=%request%`, cached, and the called goal, both read from `.pr` text: signer A gets A's key, signer B gets B's, A again gets A's. Control: the same value again is a hit |
| 3 channel | `Encryption=` and `Signing=` refused (`EncryptNotSupported`, `SignNotSupported`), also with an unset variable; the channel under the name stands |
| 4 two files | same content at two paths: different keys |

The `.pr` was written from formal by the test, not by plang-builder.

## Low — a signature's contracts are not in the key
The coder's table leaves out "nonce, created, expires, hash, bytes"; contracts are in neither list.
**Probe:** a cached call whose goal does `verify %request%, contracts ["admin"]`: the value signed with `admin` answers
`true`; then the same signer and content signed with `user` also answers `true`. Without the cached entry it is
`ContractMismatch`.
**Reach:** the second value must come from the same signer with the same content, and pass its arrival checks.
`%x!signature.contracts%` itself isn't readable (`VariableNotFound`), so only `verify` (and a goal like it) sees them.
**Fix:** add the contracts beside the signer in `Beside`.

## Note — a value held past its signer's end
A cached call that does `verify %request%` answered `true` again after the signature's own end had passed; `verify` with no
cache is `Expired`. A message that arrives expired is refused before any step (probed: `Expired`), so the cache never
stands in for the arrival check. What it does stand in for is a later `verify` inside the cached step, for as long as the
step said. That follows from caching; one docs line would say it ("don't cache a step that checks a signature").

## Note — a url in the key
With permission, making the key sends one GET for each new reference, on a hit too, whether or not the goal reads it
(probed). Without permission none is sent. A url that arrives in a message is text, not a reference (probed), so the sender
can't choose what is fetched. By reading: the gate is asked as the step's actor, so a refused reference can raise the
permission question for a goal that would never have read it. The docs say a url is downloaded. No finding.

## The table, besides contracts
Nothing else found beyond `created`/`updated`, which the codeanalyzer named.

## Run
CacheWrapTests 80, none failed. Not the full gate, not `plang --test`. semgrep not installed. No production change.
